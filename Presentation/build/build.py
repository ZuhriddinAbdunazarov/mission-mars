"""Build the deck with Chrome and the existing book capture tool. See README.md."""
import argparse
import os
import re

import subprocess
import tempfile
from pathlib import Path

import img2pdf
import pymupdf
import qrcode
import zxingcpp
from PIL import Image
from playwright.sync_api import sync_playwright
from pptx import Presentation
from pptx.util import Inches
from pptx.dml.color import RGBColor
from pptx.oxml.xmlchemy import OxmlElement
from pptx.enum.shapes import MSO_SHAPE

HERE = Path(__file__).resolve().parent
OUT = HERE.parent
ROOT = OUT.parent
PLAY = 'https://spacefrontier01.netlify.app'
BOOK = 'https://missionmars.space/book/'
CHROME = os.getenv('CHROME_PATH', 'C:/Program Files/Google/Chrome/Application/chrome.exe')
NAME = 'Mission Mars: The 2-Year Window'
BASE = OUT / 'Mission_Mars_Presentation'
README = (OUT / 'README.md').read_text(encoding='utf-8')
NOTES = re.findall(r'<summary>Speaker notes</summary>\s*(.*?)\s*</details>', README, re.S)
SLIDES = [OUT / path for path in re.findall(r'<img src="(slides/[^"]+)"', README)]
ALTS = re.findall(r'<img src="slides/[^"]+" alt="([^"]+)"', README)
assert len(NOTES) == len(SLIDES) == len(ALTS) == 12


def capture(work):
    def run(folder, *options):
        subprocess.run(['node', 'Book/scroll/tools/check.js', work/folder, '1920', '1080',
                        '--url', BOOK+'index.html', *options], cwd=ROOT, check=True)
    if not all((work/'book'/f'{n:03}.jpg').exists() for n in (6, 7, 40)):
        run('book')
    if len(list((work/'story').glob('turn_*.jpg'))) != 49:
        run('story', '--turn', ','.join(f'{6+i/24:.3f}' for i in range(49)))


def animation(work):
    frames = sorted((work/'story').glob('turn_*.jpg'))
    # Hold the fully loaded chapter opener before the first turn.
    frames = [work/'book'/'006.jpg']*5 + frames[5:] + [frames[-1]]
    filters = ("scale=960:540:flags=lanczos,"
               "drawtext=fontfile=Book/fonts/Nunito.ttf:text='AI-assisted illustration':"
               "fontsize=17:fontcolor=white:box=1:boxcolor=0x2a100a@0.96:boxborderw=7:"
               "x=w-tw-21:y=h-th-18,split[a][b];[a]palettegen=stats_mode=full[p];"
               "[b][p]paletteuse=dither=bayer:bayer_scale=3:diff_mode=rectangle")
    target = OUT/'storybook.gif'
    subprocess.run(['ffmpeg','-v','error','-y','-f','image2pipe','-framerate','10','-vcodec',
                    'mjpeg','-i','pipe:0','-filter_complex',filters,'-loop','0',target],
                   cwd=ROOT, input=b''.join(f.read_bytes() for f in frames),check=True)
    assert target.stat().st_size < 8_000_000
    with Image.open(target) as gif:
        assert gif.size == (960,540)
        total = 0
        for i in range(gif.n_frames):
            gif.seek(i)
            total += gif.info['duration']
        print('GIF',target.stat().st_size,'bytes',total,'ms')
        assert 4800 <= total <= 5200


def render(work):
    (OUT/'slides').mkdir(exist_ok=True)
    for name, link in [('play',PLAY),('read',BOOK)]:
        qr = qrcode.QRCode(error_correction=qrcode.constants.ERROR_CORRECT_M,box_size=12,border=4)
        qr.add_data(link)
        qr.make_image().save(work/(name+'.png'))
    with sync_playwright() as api:
        browser = api.chromium.launch(executable_path=CHROME, args=['--allow-file-access-from-files'])
        page = browser.new_page(viewport={'width':1920,'height':1080},device_scale_factor=1)
        page.on('pageerror', lambda e: print('Browser error', e))
        page.goto((HERE/'slides.html').as_uri()+'?assets='+work.as_uri()+'/')
        page.evaluate("async()=>{await Promise.all([...document.images].map(i=>i.decode()));await document.fonts.ready}")
        assert page.locator('section').count() == 12
        for i, file in enumerate(SLIDES):
            slide = page.locator('section').nth(i)
            slide.evaluate("s=>{document.querySelectorAll('section').forEach(p=>p.hidden=p!==s)}")
            page.evaluate("async()=>{await document.fonts.ready;await new Promise(r=>requestAnimationFrame(r))}")
            words = slide.evaluate(r"""s=>{let el=s.cloneNode(true);
                el.querySelectorAll('footer,.credit,.mark,.folio').forEach(c=>c.remove());
                el.querySelectorAll('br').forEach(b=>b.replaceWith(' '));return [...el.children].map(c=>c.textContent).join(' ').trim().split(/\s+/).filter(w=>/[\p{L}\p{N}]/u.test(w)).length}""")
            assert words <= 25, (file,words)
            for quality in (90,88,85):
                page.screenshot(path=file,quality=quality,type='jpeg')
                if file.stat().st_size < 1_000_000:
                    break
            with Image.open(file) as pic:
                assert pic.size == (1920,1080)
                if i == 11:
                    codes = {r.text for r in zxingcpp.read_barcodes(pic)}
                    assert codes == {PLAY,BOOK}, codes
            assert file.stat().st_size < 1_000_000
            print(file.name, '1920x1080', file.stat().st_size, 'bytes', words, 'words')
        links = page.eval_on_selector_all('section:last-of-type a',"""els=>els.map(a=>{
            let r=a.getBoundingClientRect();return [a.getAttribute('href'),r.x,r.y,r.width,r.height]})""")
        assert len(links)==4
        browser.close()
    assert sum(p.stat().st_size for p in SLIDES)<10_000_000
    return links


def export(links):
    pdf = BASE.with_suffix('.pdf')
    ppt = BASE.with_suffix('.pptx')
    deck = Presentation()
    deck.slide_width,deck.slide_height = Inches(40/3), Inches(7.5)
    deck.core_properties.title,deck.core_properties.author = NAME, 'Team Noven'
    source = img2pdf.convert(*map(str, SLIDES), layout_fun=img2pdf.get_fixed_dpi_layout_fun((144,144)))
    doc = pymupdf.open(stream=source,filetype='pdf')
    doc.set_metadata({'title':NAME,'author':'Team Noven'})
    toc = []
    titles = re.findall(r'^## \d+\. (.+)$',README,re.M)
    for n,(file,alt,note) in enumerate(zip(SLIDES,ALTS,NOTES)):
        slide = deck.slides.add_slide(deck.slide_layouts[6])
        image = slide.shapes.add_picture(str(file),0,0,deck.slide_width,deck.slide_height)
        image._element.nvPicPr.cNvPr.set('descr',alt)
        slide.notes_slide.notes_text_frame.text = note
        toc.append([1,titles[n],n+1])
    doc.set_toc(toc)
    last=doc[-1]
    for url,x,y,w,h in links:
        last.insert_link({'kind':pymupdf.LINK_URI,'from':pymupdf.Rect(x/2,y/2,(x+w)/2,(y+h)/2),'uri':url})
        area = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE,*[Inches(v/144) for v in (x,y,w,h)])
        area.fill.solid()
        area.fill.fore_color.rgb = RGBColor(255,255,255)
        alpha=OxmlElement('a:alpha')
        alpha.set('val','0')
        area._element.spPr.solidFill.srgbClr.append(alpha)
        area.line.fill.background()
        area.click_action.hyperlink.address=url
        area.name=url
    doc.save(pdf,garbage=4,deflate=True)
    doc.close()
    deck.save(ppt)
    assert [s.notes_slide.notes_text_frame.text for s in Presentation(ppt).slides]==NOTES
    with pymupdf.open(pdf) as check:
        assert len(check)==12 and len(check[-1].get_links())==4
        assert all(p.rect.width==960 and p.rect.height==540 for p in check)
    assert pdf.stat().st_size < 9_000_000
    print('PDF',pdf.stat().st_size,'PPTX',ppt.stat().st_size)


if __name__ == '__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--cache',type=Path,help='Optional capture cache outside the repository')
    parser.add_argument('--gif-only',action='store_true')
    parser.add_argument('--slides-only',action='store_true')
    args=parser.parse_args()
    with tempfile.TemporaryDirectory(prefix='noven-') as tmp:
        work=(args.cache or Path(tmp)).resolve()
        work.mkdir(exist_ok=True,parents=True)
        capture(work)
        if not args.slides_only:
            animation(work)
        if not args.gif_only:
            export(render(work))
