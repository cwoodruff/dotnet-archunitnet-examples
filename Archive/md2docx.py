#!/usr/bin/env python3
"""Render a Markdown document into a .docx, reusing an existing pandoc-produced
file as the style template so fonts, theme and named styles carry over."""

import copy
import re
import sys

from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn
from docx.oxml import OxmlElement
from docx.shared import Pt, Twips


# ---------------------------------------------------------------- xml helpers

def el(tag, **attrs):
    e = OxmlElement(tag)
    for k, v in attrs.items():
        e.set(qn(k), str(v))
    return e


def clear_body(doc):
    """Remove every block-level child, keeping the trailing sectPr."""
    body = doc.element.body
    sect_pr = body.find(qn('w:sectPr'))
    kept = copy.deepcopy(sect_pr) if sect_pr is not None else None
    for child in list(body):
        body.remove(child)
    if kept is not None:
        body.append(kept)
    return kept


def usable_width_twips(sect_pr):
    if sect_pr is None:
        return 9360
    pg = sect_pr.find(qn('w:pgSz'))
    mar = sect_pr.find(qn('w:pgMar'))
    w = int(pg.get(qn('w:w'))) if pg is not None else 12240
    left = int(mar.get(qn('w:left'))) if mar is not None else 1440
    right = int(mar.get(qn('w:right'))) if mar is not None else 1440
    return w - left - right


# ------------------------------------------------------------- inline parsing

TOKEN = re.compile(
    r'(?P<code>`[^`]+`)'
    r'|(?P<bold>\*\*[^*]+\*\*)'
    r'|(?P<link>\[[^\]]+\]\([^)]+\))'
    r'|(?P<italic>(?<![\w*])\*[^*\n]+\*(?![\w*]))'
)


def add_runs(paragraph, text):
    """Write `text` into `paragraph`, honouring bold / italic / code / links."""
    pos = 0
    for m in TOKEN.finditer(text):
        if m.start() > pos:
            paragraph.add_run(text[pos:m.start()])
        kind = m.lastgroup
        raw = m.group()
        if kind == 'code':
            r = paragraph.add_run(raw[1:-1])
            r.style = 'Verbatim Char'
        elif kind == 'bold':
            paragraph.add_run(raw[2:-2]).bold = True
        elif kind == 'italic':
            paragraph.add_run(raw[1:-1]).italic = True
        elif kind == 'link':
            label, url = re.match(r'\[([^\]]+)\]\(([^)]+)\)', raw).groups()
            add_hyperlink(paragraph, label, url)
        pos = m.end()
    if pos < len(text):
        paragraph.add_run(text[pos:])


def add_hyperlink(paragraph, label, url):
    part = paragraph.part
    r_id = part.relate_to(
        url,
        'http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink',
        is_external=True,
    )
    link = el('w:hyperlink', **{'r:id': r_id})
    run = el('w:r')
    rpr = el('w:rPr')
    rpr.append(el('w:rStyle', **{'w:val': 'Hyperlink'}))
    run.append(rpr)
    t = el('w:t')
    t.set(qn('xml:space'), 'preserve')
    t.text = label
    run.append(t)
    link.append(run)
    paragraph._p.append(link)


def add_bullet(paragraph):
    """Hanging-indent bullet; the template's numbering has a blank glyph."""
    pf = paragraph.paragraph_format
    pf.left_indent = Twips(360)
    pf.first_line_indent = Twips(-180)


# ----------------------------------------------------------- block rendering

def horizontal_rule(doc):
    """Empty paragraph carrying a bottom border — renders as a rule in Word."""
    p = doc.add_paragraph()
    p_pr = p._p.get_or_add_pPr()
    borders = el('w:pBdr')
    borders.append(el('w:bottom', **{
        'w:val': 'single', 'w:sz': '6', 'w:space': '1', 'w:color': 'A6A6A6',
    }))
    p_pr.append(borders)
    p.paragraph_format.space_before = Pt(6)
    p.paragraph_format.space_after = Pt(6)


def render_table(doc, rows, total_width):
    ncols = len(rows[0])
    table = doc.add_table(rows=len(rows), cols=ncols)
    try:
        table.style = doc.styles['Table']
    except KeyError:
        tbl_pr = table._tbl.tblPr
        tbl_pr.append(el('w:tblStyle', **{'w:val': 'Table'}))
    table.autofit = False

    # Weight columns by the longest cell, with sane floor/ceiling.
    weights = []
    for c in range(ncols):
        longest = max(len(re.sub(r'[*`\[\]]', '', r[c])) for r in rows)
        weights.append(max(6, min(longest, 60)))
    total_w = sum(weights)
    widths = [int(total_width * w / total_w) for w in weights]

    for r_i, row in enumerate(rows):
        for c_i, cell_text in enumerate(row):
            cell = table.cell(r_i, c_i)
            cell.width = Twips(widths[c_i])
            para = cell.paragraphs[0]
            para.style = doc.styles['Compact']
            add_runs(para, cell_text)
            if r_i == 0:
                for run in para.runs:
                    run.bold = True
        if r_i == 0:
            tr_pr = table.rows[0]._tr.get_or_add_trPr()
            tr_pr.append(el('w:tblHeader', **{'w:val': 'on'}))
    return table


def render_code(doc, lines, width_twips):
    """Render a fenced block, shrinking the font so the widest line fits the
    page. ASCII diagrams are unreadable once Word soft-wraps them."""
    longest = max((len(l) for l in lines), default=0)
    avail_pt = width_twips / 20.0
    size_pt = 11.0
    if longest:
        # Consolas advance width is ~0.55 em.
        size_pt = min(11.0, avail_pt / (0.55 * longest))
    size_pt = max(6.0, round(size_pt * 2) / 2)

    for line in lines:
        p = doc.add_paragraph(style='Source Code')
        run = p.add_run(line if line else '')
        run.style = 'Verbatim Char'
        if size_pt < 11.0:
            run.font.size = Pt(size_pt)
        pf = p.paragraph_format
        pf.space_after = Pt(0)
        pf.space_before = Pt(0)


# -------------------------------------------------------------------- parser

def split_row(line):
    line = line.strip()
    if line.startswith('|'):
        line = line[1:]
    if line.endswith('|'):
        line = line[:-1]
    return [c.strip() for c in line.split('|')]


def is_divider(line):
    return bool(re.fullmatch(r'\|?[\s:|-]+\|?', line.strip())) and '-' in line


def convert(md_path, template_path, out_path, title=None):
    doc = Document(template_path)
    sect_pr = clear_body(doc)
    width = usable_width_twips(sect_pr)

    lines = open(md_path, encoding='utf-8').read().split('\n')
    i = 0
    first_para_done = False

    while i < len(lines):
        line = lines[i]
        stripped = line.strip()

        # fenced code
        if stripped.startswith('```'):
            i += 1
            buf = []
            while i < len(lines) and not lines[i].strip().startswith('```'):
                buf.append(lines[i])
                i += 1
            i += 1
            render_code(doc, buf, width)
            continue

        if not stripped:
            i += 1
            continue

        # horizontal rule
        if re.fullmatch(r'-{3,}|\*{3,}|_{3,}', stripped):
            horizontal_rule(doc)
            i += 1
            continue

        # heading
        m = re.match(r'^(#{1,6})\s+(.*)$', stripped)
        if m:
            level = len(m.group(1))
            text = m.group(2).strip()
            style = 'Title' if level == 1 else f'Heading {min(level - 1, 9)}'
            try:
                p = doc.add_paragraph(style=style)
            except KeyError:
                p = doc.add_paragraph(style='Heading 1')
            add_runs(p, text)
            i += 1
            continue

        # table
        if stripped.startswith('|') and i + 1 < len(lines) and is_divider(lines[i + 1]):
            rows = [split_row(lines[i])]
            i += 2
            while i < len(lines) and lines[i].strip().startswith('|'):
                rows.append(split_row(lines[i]))
                i += 1
            ncols = len(rows[0])
            rows = [r + [''] * (ncols - len(r)) if len(r) < ncols else r[:ncols]
                    for r in rows]
            render_table(doc, rows, width)
            doc.add_paragraph(style='Body Text')
            continue

        # blockquote
        if stripped.startswith('>'):
            buf = []
            while i < len(lines) and lines[i].strip().startswith('>'):
                buf.append(re.sub(r'^\s*>\s?', '', lines[i]))
                i += 1
            chunk = []

            def flush(bullet=None):
                if not chunk:
                    return
                p = doc.add_paragraph(style='Block Text')
                if bullet:
                    add_bullet(p)
                    p.add_run(bullet)
                add_runs(p, ' '.join(chunk))
                chunk.clear()

            pending = None
            for b in buf + ['']:
                bs = b.strip()
                m_ol = re.match(r'^(\d+)\.\s+(.*)$', bs)
                m_ul = re.match(r'^[-*+]\s+(.*)$', bs)
                if m_ol or m_ul:
                    flush(pending)
                    pending = f'{m_ol.group(1)}.\t' if m_ol else '\u2022\t'
                    chunk.append(m_ol.group(2) if m_ol else m_ul.group(1))
                elif bs:
                    chunk.append(bs)
                else:
                    flush(pending)
                    pending = None
            flush(pending)
            continue

        # bullet list
        if re.match(r'^[-*+]\s+', stripped):
            while i < len(lines) and re.match(r'^\s*[-*+]\s+', lines[i]):
                item = re.sub(r'^\s*[-*+]\s+', '', lines[i])
                # fold continuation lines
                i += 1
                while (i < len(lines) and lines[i].strip()
                       and not re.match(r'^\s*([-*+]|\d+\.)\s+', lines[i])
                       and not lines[i].strip().startswith(('|', '#', '>', '```'))
                       and lines[i].startswith((' ', '\t'))):
                    item += ' ' + lines[i].strip()
                    i += 1
                p = doc.add_paragraph(style='Compact')
                add_bullet(p)
                p.add_run('\u2022\t')
                add_runs(p, item)
            doc.add_paragraph(style='Body Text')
            continue

        # ordered list
        if re.match(r'^\d+\.\s+', stripped):
            n = 0
            while i < len(lines) and re.match(r'^\s*\d+\.\s+', lines[i]):
                n += 1
                item = re.sub(r'^\s*\d+\.\s+', '', lines[i])
                i += 1
                while (i < len(lines) and lines[i].strip()
                       and not re.match(r'^\s*([-*+]|\d+\.)\s+', lines[i])
                       and lines[i].startswith((' ', '\t'))):
                    item += ' ' + lines[i].strip()
                    i += 1
                p = doc.add_paragraph(style='Compact')
                add_bullet(p)
                p.add_run(f'{n}.\t')
                add_runs(p, item)
            doc.add_paragraph(style='Body Text')
            continue

        # Consecutive emphasised lines (front matter, gate callouts) are their
        # own paragraphs rather than one folded run-on.
        if stripped.startswith('**'):
            style = 'Body Text' if first_para_done else 'First Paragraph'
            first_para_done = True
            while i < len(lines) and lines[i].strip().startswith('**'):
                p = doc.add_paragraph(style=style)
                p.paragraph_format.space_after = Pt(2)
                add_runs(p, lines[i].strip())
                style = 'Body Text'
                i += 1
            continue

        # paragraph (fold soft-wrapped lines)
        buf = [stripped]
        i += 1
        while i < len(lines):
            nxt = lines[i].strip()
            if (not nxt or nxt.startswith(('#', '|', '>', '```', '---', '**'))
                    or re.match(r'^([-*+]|\d+\.)\s+', nxt)):
                break
            buf.append(nxt)
            i += 1
        style = 'Body Text' if first_para_done else 'First Paragraph'
        first_para_done = True
        p = doc.add_paragraph(style=style)
        add_runs(p, ' '.join(buf))

    if title:
        doc.core_properties.title = title
    doc.save(out_path)
    print(f'wrote {out_path}')


if __name__ == '__main__':
    convert(sys.argv[1], sys.argv[2], sys.argv[3],
            sys.argv[4] if len(sys.argv) > 4 else None)
