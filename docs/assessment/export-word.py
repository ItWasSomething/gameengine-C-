"""Export the assessment pack to Word using only the Python standard library."""
import csv
import argparse
import re
import struct
from pathlib import Path
from xml.sax.saxutils import escape
from zipfile import ZipFile, ZIP_DEFLATED
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parent
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--part', choices=['all', 'a', 'bc'], default='all')
parser.add_argument('--output', help='Output DOCX filename inside the assessment folder')
args = parser.parse_args()
part = args.part
suffix = {'all': 'A-B-C', 'a': 'A', 'bc': 'B-C'}[part]
OUTPUT = ROOT / (args.output or f'MyEngine-Learning-Aims-{suffix}.docx')
if OUTPUT.parent.resolve() != ROOT or OUTPUT.suffix.lower() != '.docx':
    raise ValueError('Output must be a DOCX filename inside the assessment folder')
W = 'http://schemas.openxmlformats.org/wordprocessingml/2006/main'
R = 'http://schemas.openxmlformats.org/officeDocument/2006/relationships'
relationships = []
images = []


def run(text, bold=False, italic=False, code=False):
    if not code:
        # Word otherwise allows long file paths to run into neighbouring cells.
        text = re.sub(r'([/\\_])', lambda match: match[1] + '\u200b', text)
    props = ('<w:b/>' if bold else '') + ('<w:i/>' if italic else '')
    if code:
        props += '<w:rFonts w:ascii="Consolas" w:hAnsi="Consolas"/><w:sz w:val="18"/>'
    return f'<w:r><w:rPr>{props}</w:rPr><w:t xml:space="preserve">{escape(text)}</w:t></w:r>'


def inline(text):
    result, last = [], 0
    pattern = r'(`[^`]+`|\*\*[^*]+\*\*|\[[^\]]+\]\([^)]+\)|https?://[^\s<>)]+)'
    for match in re.finditer(pattern, text):
        result.append(run(text[last:match.start()]))
        token = match.group()
        if token.startswith('`'):
            result.append(run(token[1:-1], code=True))
        elif token.startswith('**'):
            result.append(run(token[2:-2], bold=True))
        else:
            if token.startswith(('http://', 'https://')):
                label = target = token
            else:
                label, target = re.fullmatch(r'\[([^\]]+)\]\(([^)]+)\)', token).groups()
            if target.startswith(('https://', 'http://')):
                rid = f'link{len(relationships) + 1}'
                relationships.append((rid, target))
                result.append(f'<w:hyperlink r:id="{rid}">{run(label)}</w:hyperlink>')
            else:
                result.append(run(f'{label} ({target})'))
        last = match.end()
    result.append(run(text[last:]))
    return ''.join(result)


def paragraph(text='', style='Normal', prefix='', page_break=False):
    props = f'<w:pStyle w:val="{style}"/>'
    if page_break:
        props += '<w:pageBreakBefore/>'
    return f'<w:p><w:pPr>{props}</w:pPr>{inline(prefix + text)}</w:p>'


def picture(path, caption):
    source = (ROOT / path).resolve()
    if not source.is_relative_to(ROOT):
        raise ValueError('Image path must stay inside the assessment folder')
    data = source.read_bytes()
    if data[:8] != b'\x89PNG\r\n\x1a\n':
        raise ValueError('Expected PNG image')
    width, height = struct.unpack('>II', data[16:24])
    scale = min(6.7 * 914400 / width, 6.3 * 914400 / height)
    cx, cy = int(width * scale), int(height * scale)
    number = len(images) + 1
    rid = f'image{number}'
    images.append((rid, f'figure{number}.png', data))
    drawing = f'''<w:p><w:pPr><w:jc w:val="center"/><w:keepNext/></w:pPr><w:r><w:drawing>
<wp:inline xmlns:wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing" distT="0" distB="0" distL="0" distR="0">
<wp:extent cx="{cx}" cy="{cy}"/><wp:docPr id="{number}" name="Figure {number}" descr="{escape(caption, {chr(34): '&quot;'})}"/>
<a:graphic xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main"><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/picture">
<pic:pic xmlns:pic="http://schemas.openxmlformats.org/drawingml/2006/picture"><pic:nvPicPr><pic:cNvPr id="{number}" name="{source.name}"/><pic:cNvPicPr/></pic:nvPicPr>
<pic:blipFill><a:blip r:embed="{rid}"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill>
<pic:spPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="{cx}" cy="{cy}"/></a:xfrm><a:prstGeom prst="rect"><a:avLst/></a:prstGeom></pic:spPr></pic:pic>
</a:graphicData></a:graphic></wp:inline></w:drawing></w:r></w:p>'''
    return drawing + paragraph(caption, 'Caption')


def table(rows):
    count = max(map(len, rows))
    width = 10080 // count
    border = ''.join(f'<w:{edge} w:val="single" w:sz="4" w:color="CBD5E1"/>'
                     for edge in ['top', 'left', 'bottom', 'right', 'insideH', 'insideV'])
    out = [f'<w:tbl><w:tblPr><w:tblW w:w="10080" w:type="dxa"/><w:tblLayout w:type="fixed"/><w:tblBorders>{border}</w:tblBorders></w:tblPr>',
           '<w:tblGrid>' + f'<w:gridCol w:w="{width}"/>' * count + '</w:tblGrid>']
    for i, row in enumerate(rows):
        out.append('<w:tr><w:trPr>' + ('<w:tblHeader/>' if i == 0 else '') + '</w:trPr>')
        for cell in row + [''] * (count - len(row)):
            shade = '<w:shd w:fill="E8EDF4"/>' if i == 0 else ''
            out.append(f'<w:tc><w:tcPr><w:tcW w:w="{width}" w:type="dxa"/>{shade}</w:tcPr>'
                       + paragraph(cell, 'TableText') + '</w:tc>')
        out.append('</w:tr>')
    return ''.join(out) + '</w:tbl>'


numbers = [0, 0]


def numbered(text, level):
    if level == 1:
        numbers[0] += 1
        numbers[1] = 0
        return f'{numbers[0]}. {text}'
    if level == 2:
        numbers[1] += 1
        return f'{numbers[0]}.{numbers[1]} {text}'
    return text


def markdown(path):
    lines = path.read_text(encoding='utf-8-sig').splitlines()
    out, i = [], 0
    while i < len(lines):
        line = lines[i]
        image = re.fullmatch(r'!\[(.*)\]\(([^)]+)\)', line.strip())
        if image:
            out.append(picture(image[2], image[1]))
        elif line.startswith('```'):
            language = line[3:].strip()
            if language == 'mermaid':
                out.append(paragraph('Diagram source (Mermaid)', 'Caption'))
            i += 1
            while i < len(lines) and not lines[i].startswith('```'):
                # Keep wireframes and code spacing exactly as written.
                out.append('<w:p><w:pPr><w:pStyle w:val="Code"/></w:pPr>' + run(lines[i], code=True) + '</w:p>')
                i += 1
        elif line.startswith('|'):
            rows = []
            while i < len(lines) and lines[i].startswith('|'):
                cells = [cell.strip() for cell in lines[i].strip().strip('|').split('|')]
                if not all(re.fullmatch(r':?-+:?', cell) for cell in cells):
                    rows.append(cells)
                i += 1
            out.append(table(rows))
            continue
        elif line.startswith('#'):
            heading = re.match(r'^(#{1,6})\s+(.*)', line)
            if heading:
                level = min(len(heading[1]), 3)
                out.append(paragraph(numbered(heading[2], level), f'Heading{level}', page_break=level == 1))
        elif line.lstrip().startswith(('- ', '* ')):
            # "   - item" under a numbered step is a nested bullet.
            nested = line != line.lstrip()
            out.append(paragraph(line.lstrip()[2:], 'ListNested' if nested else 'ListParagraph',
                                 prefix='\u2013 ' if nested else '\u2022 '))
        elif re.match(r'^\d+\. ', line):
            out.append(paragraph(line, 'ListParagraph'))
        elif line.strip():
            parts = [line.strip()]
            while i + 1 < len(lines) and lines[i + 1].strip() and not re.match(r'^\s*(#|\||```|- |\* |\d+\. )', lines[i + 1]):
                i += 1
                parts.append(lines[i].strip())
            out.append(paragraph(' '.join(parts)))
        i += 1
    return ''.join(out)


sections = [
    ('README.md', 'Assessment overview'),
    ('submission-status.md', 'Submission overview and evidence map'),
    ('aim-a-report.md', 'Aim A: Evaluative report'),
    ('aim-b-proposal.md', 'Aim B: Project proposal'),
    ('aim-b-design.md', 'Aim B: Software design specification'),
    ('requirements.csv', 'Requirements and acceptance criteria (B.P3)'),
    ('review-and-acceptance.md', 'Review and acceptance forms'),
    ('aim-c-development.md', 'Aim C: Development and deployment'),
    ('aim-c-testing.md', 'Aim C: Testing'),
    ('evidence/current-evidence-summary.md', 'Current verification evidence'),
    ('aim-c-evaluation.md', 'Aim C: Evaluation'),
]
if part == 'a':
    sections = [section for section in sections if section[0] == 'aim-a-report.md']
elif part == 'bc':
    sections = [section for section in sections if section[0] not in ['README.md', 'aim-a-report.md']]
# ---- Cover page (layout copied from the learner's Unit 5 submission) ----------------
COVER = {
    'a': ('Learning aim A: Explore tools and technologies for full stack development',
          'Applications and considerations for full stack development',
          'A.P1, A.P2, A.M1, A.D1'),
    'bc': ('Learning aims B and C: Design and develop a full stack solution for an identified client',
           'Designing and developing a full stack solution',
           'B.P3, B.P4, B.M2, C.P5, C.P6, C.M3, BC.D2'),
    'all': ('Learning aims A, B and C', 'Full stack development',
            'A.P1, A.P2, A.M1, A.D1, B.P3, B.P4, B.M2, C.P5, C.P6, C.M3, BC.D2'),
}
LEARNER, DATE = 'Амарбаясгалан', '30 November 2026'


def styled(text, size, color, bold=False, before=0, after=0, font='Arial'):
    props = f'<w:rFonts w:ascii="{font}" w:hAnsi="{font}" w:cs="{font}"/><w:sz w:val="{size}"/><w:color w:val="{color}"/>' + ('<w:b/>' if bold else '')
    return (f'<w:p><w:pPr><w:spacing w:before="{before}" w:after="{after}"/></w:pPr>'
            f'<w:r><w:rPr>{props}</w:rPr><w:t xml:space="preserve">{escape(text)}</w:t></w:r></w:p>')


def detail_rows(rows):
    """Label/value block with a thin rule under it, like the reference cover."""
    rule = '<w:bottom w:val="single" w:sz="4" w:color="D9DEE5"/>'
    out = ['<w:tbl><w:tblPr><w:tblW w:w="9000" w:type="dxa"/><w:tblLayout w:type="fixed"/>'
           '<w:tblBorders><w:top w:val="nil"/><w:left w:val="nil"/><w:right w:val="nil"/><w:insideV w:val="nil"/>'
           f'<w:insideH w:val="nil"/>{rule}</w:tblBorders></w:tblPr>'
           '<w:tblGrid><w:gridCol w:w="2400"/><w:gridCol w:w="6600"/></w:tblGrid>']
    for label, value, bold in rows:
        out.append('<w:tr>'
                   f'<w:tc><w:tcPr><w:tcW w:w="2400" w:type="dxa"/></w:tcPr>{styled(label, 18, "5A6472", before=60, after=60)}</w:tc>'
                   f'<w:tc><w:tcPr><w:tcW w:w="6600" w:type="dxa"/></w:tcPr>{styled(value, 22, "111111", bold=bold, before=60, after=60)}</w:tc>'
                   '</w:tr>')
    return ''.join(out) + '</w:tbl>'


aims, assignment, criteria = COVER[part]
body = styled('Pearson BTEC International Level 3 Information Technology', 18, '5A6472', before=3200, after=60)
body += styled('Unit 25: Full Stack Development', 48, '1B2440', bold=True, after=100)
body += styled(aims, 24, '222222', after=360)
body += styled('Assignment title', 17, '5A6472', after=40)
body += styled(assignment, 28, '13696B', bold=True, after=200)
body += styled('Project: MyEngine Games (approved alternative to the Dern-Support scenario)', 20, '222222', after=900)
body += detail_rows([('Learner name', LEARNER, True), ('Date', DATE, True), ('Criteria covered', criteria, True)])

# ---- Contents page: a real Word TOC (filled in when Word updates fields) ---------------
body += ('<w:p><w:pPr><w:pageBreakBefore/><w:spacing w:after="160"/></w:pPr>'
         '<w:r><w:rPr><w:b/><w:sz w:val="36"/><w:color w:val="1B2440"/></w:rPr><w:t>Contents</w:t></w:r></w:p>')
body += ('<w:p><w:r><w:fldChar w:fldCharType="begin" w:dirty="true"/></w:r>'
         r'<w:r><w:instrText xml:space="preserve"> TOC \o "1-2" \h \z \u </w:instrText></w:r>'
         '<w:r><w:fldChar w:fldCharType="separate"/></w:r>'
         '<w:r><w:t>Right-click here and choose Update Field to show the contents.</w:t></w:r>'
         '<w:r><w:fldChar w:fldCharType="end"/></w:r></w:p>')
body += styled('(If the contents list is empty, right-click it in Word and choose Update Field.)', 16, '7A828E', before=200)
for filename, title in sections:
    if filename.endswith('.csv'):
        body += paragraph(numbered(title, 1), 'Heading1', page_break=True)
        with (ROOT / filename).open(encoding='utf-8-sig', newline='') as source:
            body += table(list(csv.reader(source)))
    else:
        body += markdown(ROOT / filename)

styles = f'''<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:styles xmlns:w="{W}">
<w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Calibri" w:hAnsi="Calibri"/><w:sz w:val="22"/><w:color w:val="202B3C"/></w:rPr></w:rPrDefault><w:pPrDefault><w:pPr><w:spacing w:after="120" w:line="276" w:lineRule="auto"/></w:pPr></w:pPrDefault></w:docDefaults>
<w:style w:type="paragraph" w:default="1" w:styleId="Normal"><w:name w:val="Normal"/></w:style>
<w:style w:type="paragraph" w:styleId="Title"><w:name w:val="Title"/><w:pPr><w:spacing w:before="1200" w:after="300"/></w:pPr><w:rPr><w:b/><w:sz w:val="56"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="Subtitle"><w:name w:val="Subtitle"/><w:rPr><w:sz w:val="30"/><w:color w:val="526479"/></w:rPr></w:style>
'''
for level, size in [(1, 34), (2, 28), (3, 24)]:
    styles += f'<w:style w:type="paragraph" w:styleId="Heading{level}"><w:name w:val="heading {level}"/><w:basedOn w:val="Normal"/><w:pPr><w:keepNext/><w:spacing w:before="280" w:after="140"/><w:outlineLvl w:val="{level - 1}"/></w:pPr><w:rPr><w:b/><w:sz w:val="{size}"/></w:rPr></w:style>'
styles += '''<w:style w:type="paragraph" w:styleId="Code"><w:name w:val="Code"/><w:pPr><w:spacing w:after="0" w:line="220" w:lineRule="auto"/><w:shd w:fill="F2F4F7"/></w:pPr><w:rPr><w:sz w:val="18"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="TableText"><w:name w:val="Table Text"/><w:pPr><w:spacing w:after="80" w:line="240" w:lineRule="auto"/></w:pPr><w:rPr><w:sz w:val="18"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="ListParagraph"><w:name w:val="List Paragraph"/><w:pPr><w:ind w:left="280" w:hanging="180"/></w:pPr></w:style>
<w:style w:type="paragraph" w:styleId="ListNested"><w:name w:val="List Nested"/><w:pPr><w:spacing w:after="60"/><w:ind w:left="640" w:hanging="180"/></w:pPr></w:style>
<w:style w:type="paragraph" w:styleId="TOC1"><w:name w:val="toc 1"/><w:basedOn w:val="Normal"/><w:pPr><w:tabs><w:tab w:val="right" w:leader="dot" w:pos="10080"/></w:tabs><w:spacing w:before="60" w:after="20"/></w:pPr><w:rPr><w:sz w:val="21"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="TOC2"><w:name w:val="toc 2"/><w:basedOn w:val="Normal"/><w:pPr><w:tabs><w:tab w:val="right" w:leader="dot" w:pos="10080"/></w:tabs><w:spacing w:after="20"/><w:ind w:left="280"/></w:pPr><w:rPr><w:sz w:val="20"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="Caption"><w:name w:val="Caption"/><w:pPr><w:spacing w:after="220"/></w:pPr><w:rPr><w:i/><w:sz w:val="19"/></w:rPr></w:style></w:styles>'''
document = f'''<?xml version="1.0" encoding="UTF-8" standalone="yes"?><w:document xmlns:w="{W}" xmlns:r="{R}"><w:body>{body}<w:sectPr><w:footerReference w:type="default" r:id="footer"/><w:pgSz w:w="11906" w:h="16838"/><w:pgMar w:top="1000" w:right="900" w:bottom="1000" w:left="900" w:header="400" w:footer="400"/></w:sectPr></w:body></w:document>'''
rels = f'<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="styles" Type="{R}/styles" Target="styles.xml"/><Relationship Id="footer" Type="{R}/footer" Target="footer1.xml"/>'
for rid, target in relationships:
    rels += f'<Relationship Id="{rid}" Type="{R}/hyperlink" Target="{escape(target, {chr(34): "&quot;"})}" TargetMode="External"/>'
for rid, name, _ in images:
    rels += f'<Relationship Id="{rid}" Type="{R}/image" Target="media/{name}"/>'
rels += '</Relationships>'
files = {
    '[Content_Types].xml': '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/><Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/><Override PartName="/word/footer1.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml"/></Types>',
    '_rels/.rels': f'<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="document" Type="{R}/officeDocument" Target="word/document.xml"/></Relationships>',
    'word/document.xml': document,
    'word/styles.xml': styles,
    'word/_rels/document.xml.rels': rels,
    'word/footer1.xml': f'<w:ftr xmlns:w="{W}"><w:p><w:pPr><w:jc w:val="center"/></w:pPr>{run("Unit 25: Full Stack Development  |  Page ")}<w:fldSimple w:instr="PAGE"/></w:p></w:ftr>',
}
files['[Content_Types].xml'] = files['[Content_Types].xml'].replace('</Types>', '<Default Extension="png" ContentType="image/png"/></Types>')
for content in files.values():
    ElementTree.fromstring(content)
with ZipFile(OUTPUT, 'w', ZIP_DEFLATED) as archive:
    for name, content in files.items():
        archive.writestr(name, content.encode('utf-8'))
    for _, name, data in images:
        archive.writestr('word/media/' + name, data)
with ZipFile(OUTPUT) as archive:
    assert archive.testzip() is None
    doc = ElementTree.fromstring(archive.read('word/document.xml'))
    text = ''.join(doc.itertext())
    for aim in {'all': ['Aim A', 'Aim B', 'Aim C'], 'a': ['Aim A'], 'bc': ['Aim B', 'Aim C']}[part]:
        assert aim in text
    assert len(doc.findall('.//{' + W + '}drawing')) == len(images)
    print(f'Created {OUTPUT.name}: {len(doc.findall(".//{" + W + "}p"))} paragraphs, {len(doc.findall(".//{" + W + "}tbl"))} tables; XML and archive validated.')
