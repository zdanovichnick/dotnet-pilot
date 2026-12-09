"""Build the six static pages with Python's standard library."""
from html import escape
from pathlib import Path
import json
import re

ROOT = Path(__file__).resolve().parent
TEMPLATES = ROOT / "templates"
SOURCE = "https://github.com/zdanovichnick/dotnet-pilot/blob/HEAD"
PAGES = {
    "index": ("Platform", "Engineering workflows that understand your .NET solution."),
    "skills": ("Skills", "Explore the .NET practices bundled with DotnetPilot."),
    "pricing": ("Pricing", "DotnetPilot licensing and coding host costs."),
    "docs": ("Docs", "Install DotnetPilot for Claude Code, Codex, or Cursor."),
    "dashboard": ("Dashboard", "Inspect recent checks in the sample Orders solution."),
    "reports": ("Engineering reports", "Inspect the findings and evidence from three example engineering checks."),
}


def render(template, **values):
    return re.sub(r"{{(\w+)}}", lambda m: str(values[m[1]]), template)


def codebox(language, code):
    return (f'<div class="codebox"><header><span>{escape(language)}</span>'
            f'<button type="button" class="copy" aria-label="Copy {escape(language)} example">Copy</button></header>'
            f'<pre><code>{escape(code)}</code></pre></div>')


groups = {
    "Architecture": {"clean-architecture":"Clean architecture","ddd":"Domain-driven design","vertical-slice":"Vertical slice architecture","convention-learner":"Solution conventions","dotnet-project-init":"Project discovery"},
    "API & data": {"api-contract":"API contracts","aspnet-api-patterns":"ASP.NET Core API patterns","ef-core-patterns":"EF Core patterns","authentication":"Authentication","error-handling":"Error handling","caching":"Caching"},
    "Operations": {"logging":"Structured logging","opentelemetry":"OpenTelemetry","resilience":"Resilience"},
    "Development": {"modern-csharp":"Modern C#","net11-features":".NET 11 features","lean-dotnet":"Lean .NET","react-typescript":"React and TypeScript","ui-ux-design":"Interface design"},
    "Quality": {"testing-dotnet":".NET testing","issue-from-notes":"Issue from notes","pull-request":"Pull request practices"},
}


def catalog():
    metadata = {slug:(name,group) for group,items in groups.items() for slug,name in items.items()}
    entries = []
    for file in (ROOT.parent / "skills").glob("*/SKILL.md"):
        slug = file.parent.name
        name,group = metadata.get(slug, (slug.replace("-", " ").capitalize(),"Development"))
        doc = file.read_text(encoding="utf-8")
        desc = escape(re.search(r"^description: (.+)$", doc, re.M)[1].strip('"'))
        entries.append((name.casefold(), f'<details id="{slug}" data-group="{escape(group)}"><summary><b>{escape(name)}</b>'
                        f'<small>{escape(group)}</small></summary><div class="detail-copy"><p>{desc}</p>'
                        f'<a class="text-link" href="{SOURCE}/skills/{slug}/SKILL.md">Read skill source ↗</a></div></details>'))
    return dict(skills="\n".join(html for _,html in sorted(entries)), skill_count=len(entries),
                options="".join(f"<option>{escape(item)}</option>" for item in ["All disciplines",*groups]))


def documentation():
    clone = "git clone https://github.com/zdanovichnick/dotnet-pilot.git\ncd dotnet-pilot\nnode scripts/build-host-plugins.js"
    hosts = {
        "Claude Code": (codebox("Claude Code chat","/plugin marketplace add zdanovichnick/dotnet-pilot\n/plugin install dotnet-pilot@dotnet-pilot-marketplace\n/reload-plugins"), "/dotnet-pilot:project:init\n/dotnet-pilot:dotnet:health-check"),
        "Codex": (codebox("Terminal",clone+"\ncodex plugin marketplace add ./dist/plugins/codex\ncodex plugin add dotnet-pilot@dotnet-pilot-marketplace"), "$dnp-project-init\n$dnp-dotnet-health-check"),
        "Cursor": (codebox("Terminal",clone)+codebox("Windows · PowerShell",'$cursorPlugins = Join-Path $env:USERPROFILE ".cursor/plugins/local"\nNew-Item -ItemType Directory -Path $cursorPlugins -Force | Out-Null\nCopy-Item -LiteralPath "./dist/plugins/cursor/dotnet-pilot" -Destination $cursorPlugins -Recurse')+codebox("macOS / Linux",'mkdir -p "$HOME/.cursor/plugins/local"\ncp -R ./dist/plugins/cursor/dotnet-pilot "$HOME/.cursor/plugins/local/"')+"<p>Use the copy command for your operating system, then restart Cursor.</p>", "/dnp-project-init\n/dnp-dotnet-health-check"),
    }
    buttons,panels,verify = [],[],[]
    for host,(setup,commands) in hosts.items():
        buttons.append(f'<button data-host-choice="{host}" aria-pressed="{str(host=="Claude Code").lower()}">{host}</button>')
        panels.append(f'<div class="host-panel" data-host="{host}"><h3>{host}</h3>{setup}</div>')
        verify.append(f'<div class="host-panel" data-host="{host}">{codebox(host,commands)}</div>')
    return dict(roslyn=codebox("Terminal","dotnet tool install -g DotnetPilot.Mcp.Roslyn"),host_buttons="".join(buttons),
                host_panels="".join(panels),verify_panels="".join(verify))


checks = [
    ("architecture","Architecture boundaries","Review required","quality:check-architecture",
     "The Domain project references Infrastructure. This couples business rules to the persistence implementation.",
     "Orders.Domain/Orders.Domain.csproj", '<ProjectReference Include="../Orders.Infrastructure/Orders.Infrastructure.csproj" />',
     "Move the persistence implementation to Infrastructure. Keep its interface in the inner layer, remove the outward project reference, and rerun the architecture check."),
    ("registration","Dependency injection","Passed","dotnet:health-check",
     "The sample API registers the order repository with a scoped lifetime that matches its database context.",
     "Orders.Api/Program.cs", "builder.Services.AddDbContext<OrdersDbContext>(options =>\n    options.UseSqlite(connectionString));\nbuilder.Services.AddScoped<IOrderRepository, EfOrderRepository>();",
     "The repository and its context share the request scope. The sample contains no singleton consuming this scoped repository."),
    ("tests","Domain tests","Passed","dotnet:run-tests",
     "The sample test verifies that an order rejects a negative quantity.",
     "Orders.Tests/OrderTests.cs", '[Fact]\npublic void RejectsNegativeQuantity()\n{\n    var order = new Order();\n    Assert.Throws<ArgumentOutOfRangeException>(() => order.AddItems(-1));\n}',
     "The assertion covers the lower bound for item quantities. The example run completed with one passing test."),
]


def evidence():
    runs,nav,reports = [],[],[]
    for slug,title,status,cmd,summary,file,code,result in checks:
        state = "status review" if status=="Review required" else "status"
        runs.append(f'<a class="row-link" href="reports.html#{slug}"><b>{title}</b><span class="{state}">{status}</span><span aria-hidden="true">↗</span></a>')
        nav.append(f'<a href="#{slug}" data-report-link="{slug}">{title}</a>')
        reports.append(f'<article id="{slug}" data-report><p class="micro">ORDERS.SLN / SAMPLE REPORT</p><h2>{title}</h2>'
                       f'<span class="{state}">{status}</span><p>{summary}</p><h3>Source evidence</h3>{codebox(file,code)}'
                       f'<h3>{"Recommended change" if status=="Review required" else "Result"}</h3><p>{result}</p>'
                       f'{codebox("Claude Code command","/dotnet-pilot:"+cmd)}</article>')
    return dict(runs="".join(runs),report_nav="".join(nav),reports="".join(reports))


def build():
    tokens = json.loads((ROOT / "design-system/tokens.json").read_text(encoding="utf-8"))
    rules = []
    for group in tokens.values():
        for name, token in group.items():
            value = token["$value"]
            if token["$type"] == "fontFamily":
                value = ", ".join(f'"{font}"' if " " in font else font for font in value)
            rules.append(f"  --{name}: {value};")
    (ROOT / "assets/tokens.css").write_text(":root {\n" + "\n".join(rules) + "\n}\n", encoding="utf-8")
    content = {**catalog(),**documentation(),**evidence()}
    base = (TEMPLATES / "base.html").read_text(encoding="utf-8")
    for page,(title,description) in PAGES.items():
        nav = []
        for link in ("index","skills","pricing","docs"):
            current = ' aria-current="page"' if page==link else ""
            nav.append(f'<a href="{link}.html"{current}>{PAGES[link][0]}</a>')
        body = render((TEMPLATES / f"{page}.html").read_text(encoding="utf-8"), **content)
        html = render(base, title=title,description=description,page=page,nav="".join(nav),body=body)
        (ROOT / f"{page}.html").write_text(html, encoding="utf-8")


if __name__ == "__main__":
    build()

