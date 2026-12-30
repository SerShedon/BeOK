const journey = new URLSearchParams(location.search).get("path")==="1";
const stages = [
  ["Пробуждение", "Настроение и энергия", 0],
  ["Первые шаги", "Эффекты и квесты дня", 0],
  ["Инициатива", "Свои квесты и подарки", 20],
  ["Фокус", "Закрепление и повторы", 60],
  ["Наблюдатель", "Дневник и неделя", 150]
];
const days = [];
const rewards = [10,30,80,200];
function personalXP(date) {
  return journey ? tasks.filter(t=>t.finished===date).reduce((sum,t)=>sum+rewards[t.period],0) : 0;
}
const journal = [];
let mood, energy, assessed = false, surveyed = false;
const moods = ["Тяжело","Грустно","Спокойно","Хорошо","Отлично"];
const factors = ["Выспался","Гулял","Больше 2 ч у экрана"];
const answers = new Map();

if (journey) {
  document.querySelector("#add").textContent="＋ Добавить цель";
  document.querySelector("#add").className="link";
  document.querySelector("#tasks").before(document.querySelector("#add"));
  document.title = "BeOK · Путь героя";
  document.head.insertAdjacentHTML("beforeend",'<link rel="stylesheet" href="path.css">');
  document.querySelector("h1").textContent="Сегодня";
  document.querySelector(".grid").insertAdjacentHTML("beforebegin",`
    <nav hidden><button id="diary">Дневник</button><button id="week">Неделя</button></nav>
    <article id="start">
      <h2>Как ты сейчас?</h2>
      <div class="row">Настроение <small id="feeling"></small></div>
      <div class="scale" id="mood" role="group" aria-label="Настроение"></div>
      <div class="row">Энергия <small id="power">Нет оценки</small></div>
      <div class="scale" id="energy" role="group" aria-label="Энергия"></div>
      <button class="link" id="variant">Попробовать кристаллы</button>
      <button id="begin" class="primary" disabled>Сохранить состояние</button>
    </article>
    <article id="survey" hidden><h2>Что было сегодня?</h2><div id="questions"></div>
      <button id="reveal" class="primary">Посмотреть эффекты</button></article>
    <article id="effects" hidden><div class="row"><h2>Эффекты дня</h2><button id="change" class="link">Изменить ответы</button></div><div id="chips"></div></article>`);
  document.querySelector("footer small").textContent="Макет · Прогресс хранится до перезагрузки";
  document.querySelector("footer .row").insertAdjacentHTML("afterbegin",'<button id="fast">До следующего уровня ↗</button>');
  document.querySelector(".hero").insertAdjacentHTML("afterend",'<div id="trail" aria-label="Этапы пути"></div>');
}
// The same expression appears on the scale and inside the hood.
const faces = [
  ["#a6baff","M9 13Q12 13 15 10 M21 10Q24 13 27 13 M12 16v1 M24 16v1","M11 26Q18 18 25 26"],
  ["#8ad7fa","M12 14v3 M24 14v3","M12 25Q18 20 24 25"],
  ["#8aebd6","M12 14v3 M24 14v3","M13 23h10"],
  ["#d3f895","M12 13v3 M24 13v3","M11 21Q18 30 25 21"],
  ["#ffda71","M9 16q3-6 6 0 M21 16q3-6 6 0","M9 20Q18 33 27 20"]
];
function expression(i) {
  const [,eyes,mouth]=faces[i];
  return `<path d="${eyes}"/><path d="${mouth}"/>`;
}
const spirit=document.querySelector(".spirit");
const originalEyes=document.getElementById("spirit-eyes").innerHTML;
function setFace(i) {
  const eyes=$("spirit-eyes");
  if (i===undefined) {
    eyes.innerHTML=originalEyes;
    eyes.removeAttribute("color");
    return;
  }
  eyes.setAttribute("color",faces[i][0]);
  eyes.innerHTML=`<g transform="translate(79 79) scale(1.94 1.62)" fill="none"
    stroke="currentColor" stroke-width="2.7" stroke-linecap="round" stroke-linejoin="round">
    ${expression(i)}</g>`;
}
function initPath() {
  $("variant").onclick=()=>{
    const gems=$("energy").classList.toggle("gems");
    $("variant").textContent=gems?"Вернуть батарейки":"Попробовать кристаллы";
  };
  for (const [id,labels] of [["mood",moods],["energy",[1,2,3,4,5]]]) {
    labels.forEach((label,i)=>{
      const b=button($(id),label,()=>{
        if (id==="mood") {
          mood=i;
          setFace(i);
          $("feeling").textContent=label;
        } else {
          energy=i+1;
          $("energy").style.setProperty("--charge",energy/5);
          Array.from($("energy").children).forEach((el,j)=>el.classList.toggle("filled",j<=i));
          $("power").textContent=energy+" из 5";
          spirit.style.filter="brightness("+(0.65+energy*.1)+")";
        }
        for (const el of $(id).children) el.setAttribute("aria-pressed",el===b);
        $("begin").disabled=mood===undefined||!energy;
      });
      if (id==="energy") {
        b.setAttribute("aria-label","Энергия "+label+" из 5");
        b.style.setProperty("--battery",["#ff9989","#ffbb75","#ffda79","#a8eb99","#6df4d6"][i]);
        b.innerHTML=`<svg viewBox="0 0 40 24" aria-hidden="true">
          <rect x="2" y="3" width="33" height="18" rx="4"/>
          <path d="M38 9v6"/>
          <rect x="5" y="6" width="${i*6.75}" height="12" rx="1.5" stroke="none" fill="currentColor"/>
        </svg><span></span>`;
      }
      if (id==="mood") {
        b.setAttribute("aria-label",label);
        b.style.setProperty("--tone",faces[i][0]);
        b.innerHTML=`<svg viewBox="0 0 36 36" aria-hidden="true"><circle cx="18" cy="18" r="16"/>${expression(i)}</svg>`;
      }
    });
  }
  $("begin").onclick=()=>{assessed=true;render()};
  factors.forEach((name,i)=>{
    const row=node($("questions"),"div","","row");
    node(row,"span",name+"?");
    const group=node(row,"div","");
    group.setAttribute("role","group");
    group.setAttribute("aria-label",name);
    for (const value of ["Да","Нет","Пропуск"]) {
      const b=button(group,value,()=>{
        answers.set(i,value);
        for (const el of group.children) el.setAttribute("aria-pressed",el===b);
      });
    }
  });
  $("reveal").onclick=()=>{surveyed=true;render()};
  $("change").onclick=()=>{surveyed=false;render()};
  $("fast").onclick=()=>{
    // Simulate earlier days without changing the user's current quest marks.
    let missing=stages[rank+1][2]-past-done.size*10-tasks.filter(t=>t.finished).reduce((sum,t)=>sum+rewards[t.period],0);
    while (missing>0) {
      const xp=Math.min(30,missing);
      missing-=xp;
      const d=new Date(day);
      d.setDate(d.getDate()-days.length-1);
      days.unshift({date:iso(d),xp,example:true});
      past+=xp;
    }
    render();
  };
  $("diary").onclick=showDiary;
  $("week").onclick=()=>{
    const body=modal("Неделя");
    const rows=[...days,{date:iso(day),xp:done.size*10}].slice(-7).map(r=>({...r,xp:r.xp+personalXP(r.date)}));
    node(body,"p","За показанные дни · "+rows.reduce((sum,r)=>sum+r.xp,0)+" XP","gold");
    for (const r of rows) {
      node(body,"small",r.date+" · "+r.xp+" XP"+(r.example?" · пример":""));
      const bar=node(body,"progress","");
      bar.max=Math.max(60,...rows.map(r=>r.xp));bar.value=r.xp;bar.setAttribute("aria-label",r.date);
    }
  };
}
function showDiary() {
  const body=modal("Дневник");
  const input=field(body,"Что повлияло на твою энергию?","");
  button(body,"Записать",()=>{
    if (!input.reportValidity()) return;
    journal.unshift([iso(day),input.value.trim()]);
    showDiary();
  },"primary");
  for (const [date,text] of journal) node(body,"p",date+" · "+text,"item");
}
function showMap() {
  const body=modal("Путь героя");
  stages.forEach(([title,description,xp],i)=>{
    const row=node(body,"div","","item");
    node(row,"b",(i+1)+" · "+title+(i<=rank?" ✓":""),i<=rank?"gold":"");
    node(row,"small",description+(i>1?" · "+xp+" XP":i===1?" · после первой оценки":""));
  });
}
function advanceDay() {
  days.push({date:iso(day),xp:done.size*10});
  assessed=surveyed=false;
  mood=energy=undefined;
  answers.clear();
  $("energy").querySelectorAll("button").forEach(b=>b.classList.remove("filled"));
  $("begin").disabled=true;
  $("feeling").textContent="";
  $("power").textContent="Нет оценки";
  document.querySelectorAll("#start button,#questions button").forEach(b=>b.removeAttribute("aria-pressed"));
  spirit.style.filter="";
  setFace(undefined);
  $("energy").style.removeProperty("--charge");
  scrollTo(0,0);
}
function renderPath(xp,total) {
  if (!$("mood").children.length) initPath();
  const old=rank;
  if (assessed) rank=Math.max(rank,stages.findLastIndex(s=>total>=s[2]));
  $("date").textContent=day.toLocaleDateString("ru",{day:"numeric",month:"long"});
  $("level").textContent=(rank+1)+" · "+stages[rank][0]+" ›";
  $("score").textContent=assessed?moods[mood]+" · Энергия "+energy+"/5":"";
  $("bar").hidden=!rank||rank===4;
  $("bar").max=stages[rank+1]?.[2]||150;
  $("bar").value=total;
  $("next").textContent=rank ? "Сегодня +"+xp+" XP · Всего "+total+" XP" : "Оцени состояние, чтобы открыть квесты";
  if (rank>0&&rank<4) $("next").textContent+="\nЕщё "+(stages[rank+1][2]-total)+" XP · "+stages[rank+1][1];
  $("trail").replaceChildren();
  stages.forEach(([title],i)=>{
    const b=button($("trail"),i<rank?"✓":i+1,showMap,i<=rank?"lit":"");
    b.setAttribute("aria-label","Уровень "+(i+1)+" · "+title);
    if (i===rank) b.setAttribute("aria-current","step");
  });
  $("start").hidden=assessed;
  $("survey").hidden=!assessed||surveyed;
  $("effects").hidden=!surveyed;
  $("chips").replaceChildren();
  [["Выспался","Недосып"],["Прогулка",null],["Долгое экранное время",null],["Разминка",null]].forEach((pair,i)=>{
    const value=i===3 ? (done.has("Разминка")?"Да":"Нет") :
      i===1 && done.has("Прогулка") ? "Да" : answers.get(i);
    const text=pair[value==="Да"?0:value==="Нет"?1:2];
    if (text) {
      const good=i!==2&&value==="Да";
      const tile=button($("chips"),"",()=>{
        const body=modal(text);
        node(body,"p",i===2?"Больше двух часов у экрана. Эффект останется до конца дня.":i===3?"Разминка выполнена. Завтра можно получить эффект снова.":i===1?"Прогулка отмечена. Завтра можно получить эффект снова.":"По ответу о сне. Эффект действует до конца дня.");
      },good?"buff":"debuff");
      const paths=[
        "M38 11A20 20 0 1 0 49 40Q23 42 38 11Z M36 23H48"+(good?" M42 17V29":""),
        "M16 41 30 13 44 41 30 35Z M30 26V48 M20 48H40",
        "M21 13H39Q42 13 42 16V44Q42 47 39 47H21Q18 47 18 44V16Q18 13 21 13Z M30 21V31 M30 36V37 M27 42H33",
        "M26 17a4 4 0 1 0 8 0a4 4 0 1 0 -8 0 M16 20L30 27 44 20M30 27V35L20 45M30 35L40 45"
      ];
      tile.innerHTML=`<svg viewBox="0 0 60 60" aria-hidden="true"><path fill="#0c1b27" d="M30 2 54 15V45L30 58 6 45V15Z"/><path stroke-width="3" d="${paths[i]}"/></svg>`;
      node(tile,"small",good?"＋ Баф":"− Дебаф");
      node(tile,"b",text);
      node(tile,"span","До конца дня");
    }
  });
  if (!$("chips").children.length) node($("chips"),"small","Пока нет активных эффектов");
  const grid=document.querySelector(".grid");
  grid.hidden=!surveyed;
  grid.firstElementChild.hidden=rank<2;
  grid.classList.toggle("single",rank<2);
  document.querySelector("nav").hidden=rank<4;
  $("fast").hidden=!surveyed||rank>=4;
  $("tomorrow").hidden=!surveyed;
  if (rank>old) {
    const body=modal("Уровень "+(rank+1)+" · "+stages[rank][0]);
    dialog.classList.add("celebrate");
    const badge=node(body,"div",rank+1,"badge");
    badge.setAttribute("aria-hidden","true");
    for (let i=0;i<12;i++) node(badge,"i","").style.setProperty("--angle",i*30+"deg");
    node(body,"p","✦ "+stages[rank][1],"gold");
    node(body,"p",["","Ответь на вопросы или пропусти их, чтобы перейти к квестам.","Создай своё дело и выбери подарок за него.","Закрепи главное дело или выбери дни повтора.","Записывай события и сравнивай опыт за семь дней."][rank]);
    $("close").textContent="Продолжить";
    dialog.onclose=()=>{dialog.classList.remove("celebrate");$("close").textContent="Закрыть";dialog.onclose=null};
    scrollTo(0,0);
  }
}
