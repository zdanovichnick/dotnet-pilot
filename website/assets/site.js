"use strict";

document.documentElement.classList.add("has-js");
const menu = document.querySelector(".mobile-menu");
const navigation = document.getElementById("primary");

function closeMenu() {
  menu.setAttribute("aria-expanded", "false");
  navigation.classList.remove("open");
}

menu.addEventListener("click", () => {
  const open = menu.getAttribute("aria-expanded") === "false";
  menu.setAttribute("aria-expanded", String(open));
  navigation.classList.toggle("open", open);
});
document.addEventListener("keydown", event => {
  if (event.key === "Escape" && menu.getAttribute("aria-expanded") === "true") {
    closeMenu();
    menu.focus();
  }
});
matchMedia("(min-width:701px)").addEventListener("change", closeMenu);

const search = document.getElementById("skill-search");
if (search) {
  const discipline = document.getElementById("discipline");
  const entries = [...document.querySelectorAll(".catalog details")];
  function filterSkills() {
    const query = search.value.toLowerCase().trim();
    let matches = 0;
    for (const entry of entries) {
      const matchesGroup = discipline.selectedIndex === 0 || entry.dataset.group === discipline.value;
      entry.hidden = !(matchesGroup && entry.textContent.toLowerCase().includes(query));
      if (!entry.hidden) matches++;
    }
    document.getElementById("skill-count").textContent = matches + (matches === 1 ? " skill" : " skills");
    document.querySelector(".empty").hidden = matches !== 0;
  }
  search.addEventListener("input", filterSkills);
  discipline.addEventListener("change", filterSkills);
  document.getElementById("reset-search").addEventListener("click", () => {
    search.value = "";
    discipline.selectedIndex = 0;
    filterSkills();
    search.focus();
  });
  function revealSkill() {
    const entry = document.getElementById(location.hash.slice(1));
    if (entry?.matches(".catalog details")) {
      search.value = "";
      discipline.selectedIndex = 0;
      filterSkills();
      entry.open = true;
      entry.scrollIntoView();
    }
  }
  filterSkills();
  revealSkill();
  window.addEventListener("hashchange", revealSkill);
}

const choices = [...document.querySelectorAll("[data-host-choice]")];
function selectHost(host) {
  for (const choice of choices) {
    choice.setAttribute("aria-pressed", String(choice.dataset.hostChoice === host));
  }
  for (const panel of document.querySelectorAll("[data-host]")) {
    panel.hidden = panel.dataset.host !== host;
  }
}
for (const choice of choices) {
  choice.addEventListener("click", () => selectHost(choice.dataset.hostChoice));
}
if (choices.length) selectHost(choices[0].dataset.hostChoice);

const announcement = document.getElementById("announcement");
for (const button of document.querySelectorAll(".copy")) {
  button.addEventListener("click", async () => {
    const code = button.closest(".codebox").querySelector("code");
    try {
      await navigator.clipboard.writeText(code.textContent);
      announcement.textContent = "Example copied to clipboard.";
      button.textContent = "Copied";
    } catch {
      const range = document.createRange();
      range.selectNodeContents(code);
      const selection = window.getSelection();
      selection.removeAllRanges();
      selection.addRange(range);
      announcement.textContent = "Code selected. Use your device’s copy command.";
      button.textContent = "Code selected";
    }
    window.setTimeout(() => { button.textContent = "Copy"; }, 1800);
  });
}

const reports = [...document.querySelectorAll("[data-report]")];
function showReport() {
  const selected = reports.find(report => report.id === location.hash.slice(1)) || reports[0];
  for (const report of reports) report.hidden = report !== selected;
  for (const link of document.querySelectorAll("[data-report-link]")) {
    if (link.dataset.reportLink === selected.id) link.setAttribute("aria-current", "true");
    else link.removeAttribute("aria-current");
  }
  announcement.textContent = selected.querySelector("h2").textContent + " report selected.";
}
if (reports.length) {
  showReport();
  window.addEventListener("hashchange", showReport);
}

