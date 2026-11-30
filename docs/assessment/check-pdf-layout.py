"""Inspect page bounds and render contact sheets for exported assessment PDFs."""
import sys
import json
from pathlib import Path

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / 'artifacts' / 'assessment-tools'))
import pymupdf as fitz

assessment = root / 'docs' / 'assessment'
output = root / 'artifacts' / 'assessment-layout'
output.mkdir(exist_ok=True)
results = []
for part in ['A', 'B-C']:
    path = assessment / f'MyEngine-Learning-Aims-{part}-v3.pdf'
    document = fitz.open(path)
    pages, figures = [], []
    for number, page in enumerate(document):
        words = page.get_text('words')
        outside = [word[:5] for word in words if word[0] < -1 or word[1] < -1 or word[2] > page.rect.width + 1 or word[3] > page.rect.height + 1]
        pages.append({'page': number + 1, 'words': len(words), 'outsidePage': outside})
        if page.get_image_info():
            figures.append(number + 1)
            page.get_pixmap(matrix=fitz.Matrix(1.2, 1.2)).save(output / f'{part}-page-{number + 1}.png')
    for start in range(0, len(document), 9):
        sheet = fitz.open()
        canvas = sheet.new_page(width=720, height=1050)
        for slot, page_number in enumerate(range(start, min(start + 9, len(document)))):
            col, row = slot % 3, slot // 3
            rect = fitz.Rect(col * 240 + 5, row * 350 + 20, col * 240 + 235, row * 350 + 345)
            canvas.show_pdf_page(rect, document, page_number)
            canvas.insert_text((col * 240 + 10, row * 350 + 14), f'{part} / Page {page_number + 1}', fontsize=9)
        canvas.get_pixmap(matrix=fitz.Matrix(1.7, 1.7)).save(output / f'{part}-contact-{start // 9 + 1}.png')
    document[0].get_pixmap(matrix=fitz.Matrix(1.2, 1.2)).save(output / f'{part}-cover.png')
    results.append({'file': path.name, 'pages': len(document), 'figurePages': figures, 'pageChecks': pages})
    assert not any(page['outsidePage'] for page in pages), 'Text outside page bounds'
    assert all(page['words'] > 5 for page in pages), 'Unexpected blank page'
(assessment / 'evidence' / 'pdf-layout-2026-11-30.json').write_text(json.dumps(results, indent=2), encoding='utf-8')
for result in results:
    print(f"{result['file']}: {result['pages']} pages, no off-page text or blank pages; figure pages {result['figurePages']}")
