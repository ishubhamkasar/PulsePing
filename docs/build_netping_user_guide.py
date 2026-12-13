"""Editable source for the Netping Pro guide. Run with Python and ReportLab."""
from pathlib import Path

from reportlab.lib.colors import HexColor, white
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.pdfgen import canvas
from reportlab.platypus import Paragraph

REVISION = "2.0 | 2 December 2026"
PAGES = [
    (
        "Start monitoring",
        "Netping Pro is a Windows dashboard for continuously checking host reachability, latency and packet loss.",
        [
            ("Run your first ping", "Enter a hostname or IP address in an empty pane, such as <b>8.8.8.8</b> or <b>1.1.1.1</b>. Select <b>Ping</b> or press <b>Enter</b>. Use <b>Add Host</b> to create another pane."),
            ("Pause or resume monitoring", "Use <b>Pause</b> or <b>Resume</b> in an individual pane. Select <b>Start / pause all</b> or press <b>F5</b> to control the configured hosts together."),
            ("Read a monitor", "<b>Online</b> means a probe received a reply. <b>Offline</b> means a probe timed out or failed. <b>Waiting</b> appears while the app is awaiting a result. A timeout alone cannot determine whether a device is offline or filters ICMP."),
            ("Understand the numbers", "Individual replies show latency in milliseconds. The footer shows average latency, packet loss and the configured interval. Wider panes show timestamps. The latency chart scrolls as samples arrive and leaves gaps for timeouts."),
            ("Change timing", "Open the sliders icon in a host pane to set the interval (1-60 seconds), timeout (100-5,000 milliseconds), or paused state. In a restored window, the row shine sweeps one row at a time and moves faster at shorter intervals. Maximizing hides the shine."),
        ],
    ),
    (
        "Arrange and reuse hosts",
        "Choose a layout that fits your screen and keep repeat monitoring setups ready to load.",
        [
            ("Change the dashboard layout", "Open <b>Columns</b> and choose one to four grid columns, or <b>Side by side - single row</b> for equally sized vertical panes. In very narrow single-row layouts, each pane becomes a host/status strip. Widen the window to restore the individual controls."),
            ("Detach, reattach or remove", "Use the pop-out icon on a pane to open it in its own window. Close that monitor window to return it to the dashboard. Use the pane's <b>X</b> to remove or clear it."),
            ("Switch themes", "Open the three-dot menu and select <b>Light theme</b> or <b>Dark theme</b>. Online and offline colors apply to the pane and its results."),
            ("Give a host an alias", "Open <b>Aliases</b>, enter a short alias and the destination address, then select <b>Save alias</b>. Use the alias in a monitor or Traceroute. After editing an alias, start the monitor again to resolve the new address."),
            ("Save and load a favorite set", "Open <b>Favorite sets</b>, name the group and select <b>Save current hosts</b>. Select a saved set and load it when needed. Loading replaces the current dashboard and opens the saved hosts paused so you can review them first."),
        ],
    ),
    (
        "View history and alerts",
        "Use status changes for a quick view of outages, and probe logs when you need individual results.",
        [
            ("Review status history", "Open the three-dot menu and select <b>Status history</b>. Review the time, host and status for recent transitions and alert activity. To retain individual probes beyond the current session, start a probe log."),
            ("Read desktop status strips", "A host change appears above the Windows taskbar at the lower right. Green up arrows indicate a reply and red down arrows indicate a failure. Multiple changes stack. Each strip closes on its own after 30 seconds or when you select its <b>X</b>."),
            ("Configure threshold alerts", "Open <b>Alerts</b> and set a consecutive-failure threshold. Enable the optional desktop alert for threshold outages and recovery. Each failure still appears in the host's results as it happens."),
            ("Configure optional email alerts", "In <b>Alerts</b>, enable email and enter your STARTTLS SMTP relay, port, sender and recipient. Add credentials if your relay requires them, then select <b>Apply</b>. These settings are session-only. Outage emails include the monitored address and are rate-limited."),
            ("Start or stop probe logging", "Choose <b>Start probe logging</b> and save a new <b>.jsonl</b> file. Each accepted probe records its time, host and outcome, with latency for successful replies. Use <b>Stop probe logging</b> to flush the file. Start a new file if the 10 MiB limit is reached."),
        ],
    ),
    (
        "Move host lists and trace routes",
        "Import addresses from local files or follow the hop-by-hop path to a destination.",
        [
            ("Import a host list", "Open <b>Import host list</b>. A Netping Pro <b>.json</b> list restores saved monitor definitions. A <b>.docx</b>, <b>.xlsx</b> or <b>.txt</b> file is scanned locally for unique IP addresses and adds paused hosts. Review the imported addresses before pressing <b>F5</b>."),
            ("Export your hosts", "Open <b>Export host list</b> and choose <b>Excel (.xlsx)</b>, <b>Text (.txt)</b> or <b>Netping Pro JSON (.json)</b>. Use JSON for a round trip with monitor timing and pause settings. Export before loading another favorite set if you need to retain the current layout's host definitions."),
            ("Trace a route", "Open <b>Traceroute</b>, enter a hostname, IP address or saved alias, and select <b>Trace route</b>. A moving pulse follows the route as numbered hop pins appear. Pins show a reported latency when available. Dashed segments mark timeouts. The output beneath the map contains full hop details."),
            ("Interpret incomplete results", "The map represents network hop order. It uses a schematic layout without geographic lookup. A router can decline to reply while still forwarding packets, so later hops may respond after a timeout. Use <b>Cancel</b> to stop an active trace."),
            ("Check your build and update channel", "Open <b>About Netping Pro</b> to see the version. Standalone builds use <b>Check for updates</b>. Microsoft Store builds receive updates through the Store."),
        ],
    ),
]

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "output" / "pdf" / "Netping-Pro-User-Guide.pdf"
INK = HexColor("#14263A")
MUTED = HexColor("#4A6072")
TEAL = HexColor("#006E62")
PAPER = HexColor("#F7FAFA")


def draw_text(pdf, text, x, top, width, size, leading, color=INK, bold=False):
    style = ParagraphStyle("guide", fontName="Helvetica-Bold" if bold else "Helvetica",
                           fontSize=size, leading=leading, textColor=color)
    paragraph = Paragraph(text, style)
    _, height = paragraph.wrap(width, 1000)
    paragraph.drawOn(pdf, x, top - height)
    return height


def build():
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    pdf = canvas.Canvas(str(OUTPUT), pagesize=A4)
    pdf.setTitle("Netping Pro User Guide")
    pdf.setAuthor("Netping Pro")
    width, height = A4
    margin = 47
    body_width = width - margin * 2

    for number, (title, introduction, sections) in enumerate(PAGES, 1):
        pdf.bookmarkPage(f"page-{number}")
        pdf.addOutlineEntry(title, f"page-{number}", level=0)
        pdf.setFillColor(PAPER)
        pdf.rect(0, 0, width, height, fill=1, stroke=0)
        pdf.setFillColor(TEAL)
        pdf.rect(0, height - 7, width, 7, fill=1, stroke=0)
        draw_text(pdf, "NETPING PRO  /  USER GUIDE", margin, height - 48, body_width, 10, 12, TEAL, True)
        draw_text(pdf, title, margin, height - 77, body_width, 29, 33, INK, True)
        intro_height = draw_text(pdf, introduction, margin, height - 123, body_width, 12, 17, MUTED)
        top = height - 123 - intro_height - 23

        for heading, description in sections:
            pdf.setFillColor(white)
            pdf.roundRect(margin, top - 85, body_width, 85, 9, fill=1, stroke=0)
            draw_text(pdf, heading, margin + 15, top - 12, body_width - 30, 13, 16, TEAL, True)
            detail_height = draw_text(pdf, description, margin + 15, top - 34, body_width - 30, 10.8, 14)
            if detail_height > 48:
                raise ValueError(f"Section exceeds its card: {heading}")
            top -= 96

        pdf.setStrokeColor(HexColor("#C8DEDA"))
        pdf.line(margin, 61, width - margin, 61)
        draw_text(pdf, REVISION, margin, 49, body_width, 9, 12, MUTED)
        pdf.setFillColor(TEAL)
        pdf.setFont("Helvetica-Bold", 9)
        pdf.drawRightString(width - margin, 40, f"{number} / {len(PAGES)}")
        pdf.showPage()

    pdf.save()


if __name__ == "__main__":
    build()
