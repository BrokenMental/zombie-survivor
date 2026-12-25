"use strict";

const zombies = document.body.dataset.page === "zombies";
const enemies = [
  ["Walker", "일반형", "한쪽 발을 끌며 접근합니다. 몽둥이를 든 개체도 있습니다."],
  ["Runner", "빠른형", "큰 보폭으로 달리며 이동 경로를 앞질러 옵니다."],
  ["Brute", "브루트", "덩치가 크고 느립니다. 한 걸음마다 발을 오래 디딥니다."],
  ["Ambusher", "앰부셔", "소리가 나면 그쪽을 살피고 가까운 표적을 향해 가속합니다."],
  ["Croucher", "웅크린형", "앞을 보지 못합니다. 소리가 난 곳으로 몸을 낮춰 접근합니다."],
  ["Tracker", "추적형", "멀리서 표적을 발견하면 울음으로 주변 좀비를 부릅니다."],
  ["Brawler", "난타형", "다음 공격까지 회복 시간이 짧습니다. 붕대 감은 손이 특징입니다."],
  ["Charger", "돌진형", "팔을 들어 돌진을 예고한 뒤 한 방향으로 달려듭니다."],
  ["Armored", "장갑형", "소리를 듣지 못합니다. 어깨 보호대를 착용하며 잘 밀리지 않습니다."],
  ["Lunger", "긴팔형", "팔을 들어 공격을 예고한 뒤 먼 거리까지 뻗습니다."]
];

const actions = [
  ["walk", "걷기", "W", "발이 땅에 닿는 순간과 반대쪽 팔이 앞으로 나오는 시점을 비교하세요."],
  ["run", "달리기", "Shift + W", "상체 기울기와 보폭, 뒤로 뻗은 팔과 배낭 사이의 간격을 확인하세요."],
  ["jump", "점프", "Ctrl", "도약 전 무릎을 굽히는 순간부터 공중 자세와 착지까지 이어집니다."],
  ["roll", "구르기", "X", "어깨가 지면을 통과하는지, 일어날 때 두 발로 균형을 잡는지 살펴보세요."],
  ["crouch", "앉아 걷기", "C + W", "무릎을 굽히며 몸을 낮출 때 머리와 손의 높이를 확인하세요."],
  ["prone", "엎드리기", "Z", "몸을 낮추고 손으로 바닥을 짚는 과정을 측면에서 확인하세요."],
  ["crawl", "앞 포복", "Z → W", "배낭과 어깨의 움직임, 팔꿈치와 무릎의 교차를 확인하세요."],
  ["side", "옆 포복", "Z → D", "방향 추적 시점에서 정면을 향한 채 오른쪽으로 포복합니다."],
  ["Fists", "주먹", "자동 공격", "주먹이 뻗는 순간과 몸통이 다시 정면으로 돌아오는 시점을 비교하세요."],
  ["Club", "몽둥이", "자동 공격", "휘두르기 전 손의 위치와 타격 후 어깨가 돌아오는 궤적을 확인하세요."],
  ["Pistol", "권총", "자동 사격", "총을 받치는 손과 반동 후 총구가 향하는 방향을 확인하세요."],
  ["Shotgun", "산탄총", "자동 사격", "견착 위치와 사격 직후 양손의 움직임을 측면에서 확인하세요."],
  ["Smg", "기관단총", "자동 사격", "연사 중 손과 총의 간격, 총구 반동을 프레임별로 비교하세요."],
  ["Rifle", "소총", "자동 사격", "총구부터 개머리판까지, 반동이 어깨에 전달되는 모습을 확인하세요."],
  ["hit", "피격", "피해 발생", "피격 직후 상체가 젖혀졌다가 중심을 되찾는 짧은 동작입니다."],
  ["Water", "생수 마시기", "아이템", "병을 들어 입에 대고 기울였다가 다시 내립니다."],
  ["Snack", "간식 먹기", "아이템", "간식을 쥔 손과 입이 가까워지는 순간을 확인하세요."],
  ["Medkit", "응급 키트", "아이템", "왼팔에 키트를 대고 오른손으로 누르는 동작입니다."],
  ["TraumaKit", "특수 구급함", "아이템", "가슴 앞에서 케이스를 받치고 끈을 옆으로 당깁니다."]
];

const $ = selector => document.querySelector(selector);
const entries = zombies ? enemies : actions;
const number = n => String(n).padStart(2, "0");
const icon = path => `<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"
  stroke-width="2" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true"><path d="${path}"/></svg>`;
const buttons = names => names.map((name, i) =>
  `<button type="button" data-index="${i}">${name}</button>`).join("");

function library() {
  if (zombies) return enemies.map(([id, name], i) => `
    <button class="card" data-entry="${i}">
      <span class="tag">Z–${number(i+1)}</span>
      <canvas width="512" height="512" aria-hidden="true"></canvas>
      <strong>${name}</strong><small>${id}</small>
    </button>`).join("");
  return [["이동과 자세", 0, 8], ["전투와 피격", 8, 15], ["소비품 사용", 15, 19]].map(([title, from, to]) => `
    <section><h2>${title}</h2>
      <div class="rows">${actions.slice(from, to).map(([, name, key], i) => `
        <button class="row" data-entry="${from+i}"><strong>${name}</strong><kbd>${key}</kbd></button>`).join("")}</div>
    </section>`).join("");
}

document.body.insertAdjacentHTML("beforeend", `
  <header><div class="bar">
    <div class="brand"><i></i>ZOMBIE SURVIVOR <span>캐릭터 검수</span></div>
    <nav aria-label="검수 페이지">
      <a href="zombies.html" ${zombies ? 'aria-current="page"' : ""}>좀비 도감</a>
      <a href="player.html" ${zombies ? "" : 'aria-current="page"'}>플레이어 동작</a>
    </nav>
  </div></header>
  <main>
    <div class="catalog">
      <div class="heading">
        <h1>${zombies ? "좀비 도감" : "플레이어 동작"}</h1>
        <span class="count">${entries.length}${zombies ? "종" : "개"}</span>
      </div>
      <p>${zombies ? "유형을 선택하면 같은 각도와 동작으로 비교할 수 있습니다." : "기본 키 기준입니다. 동작을 선택해 반복 재생하거나 한 프레임씩 살펴보세요."}</p>
      <div class="library">${library()}</div>
    </div>
    <section class="viewer" aria-label="캐릭터 상세 검수">
      <div class="title"><div><span id="code"></span><h2 id="name" aria-live="polite"></h2></div>
        <button id="expand" aria-label="확대 보기" title="확대 보기">${icon("M4 9V4H9 M15 4H20V9 M20 15V20H15 M9 20H4V15")}</button>
      </div>
      <div class="stage">
        <div class="views switch" role="group" aria-label="시점">${buttons(["앞쪽", "측면", "뒤쪽"])}</div>
        <canvas id="model" width="512" height="512"></canvas>
        <span id="error" role="alert" hidden>렌더링 파일을 열지 못했습니다. media 폴더를 확인하세요.</span>
      </div>
      ${zombies ? `<div class="poses switch" role="group" aria-label="자세">${buttons(["대기", "보행", "공격"])}</div>` : ""}
      <div class="transport">
        <div class="timeline"><span id="phase"></span><input id="seek" aria-label="프레임" type="range" min="0" step="1"><output for="seek" aria-live="off"></output></div>
        <div class="controls">
          <button id="prev" title="이전 프레임 (←)" aria-label="이전 프레임">${icon("M5 5V19 M19 5L9 12L19 19Z")}</button>
          <button id="play"></button>
          <button id="next" title="다음 프레임 (→)" aria-label="다음 프레임">${icon("M19 5V19 M5 5L15 12L5 19Z")}</button>
          <div class="speeds switch" role="group" aria-label="재생 속도">${buttons(["0.25×", "0.5×", "1×"])}</div>
        </div>
      </div>
      <div class="info"><div id="details"></div><p id="note"></p></div>
    </section>
  </main>
  <dialog aria-label="확대 보기"></dialog>
  <footer><span>↑ ↓ &nbsp; 항목 이동　 ← → &nbsp; 프레임 이동　 Space &nbsp; 재생 · 정지　 1 2 3 &nbsp; 시점</span>
    <span>${zombies ? "보행은 한 주기 기준 · 공격은 유형별 예고와 회복 시간 적용" : "Unity 플레이 모드 · 초당 20프레임 · 인물 중심 촬영"}</span>
  </footer>`);

if (zombies) {
  const lineup = new Image();
  lineup.onload = () => document.querySelectorAll(".card canvas").forEach((canvas, i) => {
    const kind = film.clips[enemies[i][0]].kind;
    canvas.getContext("2d").drawImage(lineup, (kind%5)*512, Math.floor(kind/5)*512, 512, 512, 0, 0, 512, 512);
  });
  lineup.onerror = () => $("#error").hidden = false;
  lineup.src = "media/lineup.webp";
}

const ctx = $("#model").getContext("2d");
const seek = $("#seek");
const play = $("#play");
const rates = [.25, .5, 1];
let index, sheet, clip, length, frame, offset, timer;
let angle = zombies ? 0 : 1;
let pose = 1, rate = 2, playing = !matchMedia("(prefers-reduced-motion: reduce)").matches;

function mark(selector, selected) {
  document.querySelectorAll(selector).forEach((button, i) => button.setAttribute("aria-pressed", i === selected));
}

function select(i) {
  index = (i + entries.length) % entries.length;
  const [id, name, hint, note] = entries[index];
  clip = film.clips[id];
  mark("[data-entry]", index);
  $("#code").textContent = (zombies ? "Z" : "P") + "–" + number(index+1);
  $("#name").textContent = name;
  $("#note").textContent = zombies ? hint : note;
  $("#model").setAttribute("aria-label", name + " 검수 영상");
  if (zombies) {
    const stats = [["체력", clip.health], ["접촉 피해", clip.contactDamage], ["속도", clip.speed + " m/s"],
      ["시야", clip.blind ? "없음" : clip.sightDistance + " m"], ["청각", ["조사", "방향 확인", "없음"][clip.hearing]]];
    $("#details").innerHTML = stats.map(([k,v]) => `<div><small>${k}</small><b>${v}</b></div>`).join("");
  } else {
    $("#details").textContent = hint === "아이템" ? "I  ·  아이템 사용 후 창 닫기" : hint;
  }
  $("#error").hidden = true;
  const image = new Image();
  sheet = image;
  image.onload = () => { if (sheet === image) render(); };
  image.onerror = () => { if (sheet === image) $("#error").hidden = false; };
  image.src = `media/${id}.webp`;
  resetClip(zombies && !playing ? frame : 0);
}

function resetClip(start = 0) {
  frame = start;
  offset = zombies ? [0, 1, 17][pose] : 0;
  length = zombies ? [1, 16, 9][pose] : clip.count;
  mark(".poses button", pose);
  seek.max = length-1;
  for (const control of [seek, play, $("#prev"), $("#next")]) control.disabled = length === 1;
  render();
}

function render() {
  clearTimeout(timer);
  const active = playing && length > 1;
  const label = active ? "일시정지" : "재생";
  if (play.getAttribute("aria-label") !== label) {
    play.innerHTML = icon(active ? "M8 5V19 M16 5V19" : "M6 4L19 12L6 20Z");
    play.title = label + " (Space)";
    play.setAttribute("aria-label", label);
  }
  seek.value = frame;
  seek.style.setProperty("--progress", (frame / Math.max(1, length-1)) * 100 + "%");
  const attack = zombies && pose === 2;
  $("#phase").textContent = attack ? (frame < 4 ? "예고" : frame === 4 ? "타격" : "회복") : "";
  $("output").textContent = number(frame+1) + " / " + number(length);
  seek.setAttribute("aria-valuetext", (frame+1) + " / " + length + " " + $("#phase").textContent);
  ctx.clearRect(0, 0, film.size, film.size);
  if (!sheet.complete || !sheet.naturalWidth) return;
  const n = angle * clip.count + offset + frame;
  const {x, y, w, h} = clip;
  ctx.drawImage(sheet, n % film.columns * w, Math.floor(n / film.columns) * h, w, h, x, y, w, h);
  if (!active || document.hidden) return;
  let ms = zombies ? 1000/16 : 50;
  if (attack) {
    // The fifth pose is contact. Pause briefly at rest before repeating.
    ms = frame === 8 ? 350 : 250 * (frame < 4 ? clip.attackWindup : clip.attackRecovery);
  }
  timer = setTimeout(() => { frame = (frame+1) % length; render(); }, ms / rates[rate]);
}

function step(value) {
  if (length < 2) return;
  playing = false;
  frame = (value + length) % length;
  render();
}

function choose(group, initial, change) {
  const selector = "." + group + " button";
  mark(selector, initial);
  document.querySelectorAll(selector).forEach((button, i) => {
    button.onclick = () => { mark(selector, i); change(i); };
  });
}

choose("views", angle, i => { angle = i; render(); });
choose("speeds", rate, i => { rate = i; render(); });
choose("poses", pose, i => { pose = i; resetClip(); });
document.querySelectorAll("[data-entry]").forEach((button, i) => {
  button.onclick = () => {
    select(i);
    if (matchMedia("(max-width: 900px)").matches) $(".viewer").scrollIntoView({block: "start"});
  };
});
seek.oninput = () => step(Number(seek.value));
play.onclick = () => { playing = !playing; render(); };
$("#prev").onclick = () => step(frame-1);
$("#next").onclick = () => step(frame+1);
const dialog = $("dialog");
const expand = $("#expand");
expand.onclick = () => {
  if (dialog.open) return dialog.close();
  dialog.append($(".viewer"));
  dialog.showModal();
  expand.title = "확대 종료 (Esc)";
  expand.setAttribute("aria-label", expand.title);
  expand.innerHTML = icon("M5 5L19 19 M19 5L5 19");
};
dialog.onclose = () => {
  $("main").append($(".viewer"));
  expand.title = "확대 보기";
  expand.setAttribute("aria-label", expand.title);
  expand.innerHTML = icon("M4 9V4H9 M15 4H20V9 M20 15V20H15 M9 20H4V15");
  expand.focus({preventScroll: true});
};
document.onvisibilitychange = render;
document.addEventListener("keydown", event => {
  if (event.ctrlKey || event.metaKey || event.altKey) return;
  switch (event.code) {
    case "Space": if (!event.repeat) play.click(); break;
    case "ArrowLeft": step(frame-1); break;
    case "ArrowRight": step(frame+1); break;
    case "ArrowUp": select(index-1); break;
    case "ArrowDown": select(index+1); break;
    case "Digit1": case "Digit2": case "Digit3":
      document.querySelectorAll(".views button")[Number(event.code.at(-1))-1].click(); break;
    default: return;
  }
  event.preventDefault();
});
select(zombies ? 0 : 1);
