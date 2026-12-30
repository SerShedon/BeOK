const $ = id => document.getElementById(id);
const dialog = document.querySelector("dialog");
const form = document.querySelector("form");
const names = ["Старт", "Фокус", "Ритм"];
const thresholds = [0, 10, 60];
const horizons = ["День", "Неделя", "Месяц", "Год"];
const actions = ["Прогулка", "Разминка", "Тренировка", "Музыка", "Разговор", "Цель по шагам"];
const day = new Date();
const done = new Set();
const tasks = [];
let past = 0, rank = 0, pinned;
function iso(d) {
  return new Date(d.getTime() - d.getTimezoneOffset()*60000).toISOString().slice(0,10);
}
function deadline(period) {
  const d = new Date(day);
  if (period === 1) d.setDate(d.getDate() + (7-d.getDay())%7);
  if (period === 2) d.setMonth(d.getMonth()+1,0);
  if (period === 3) d.setMonth(11,31);
  return iso(d);
}
function node(parent, tag, text, cls="") {
  const el = document.createElement(tag);
  el.textContent = text;
  el.className = cls;
  parent.append(el);
  return el;
}
function button(parent, title, fn, cls="") {
  const el = node(parent,"button",title,cls);
  el.type = "button";
  el.onclick = fn;
  return el;
}
function modal(title, submit, label="Сохранить") {
  $("heading").textContent = title;
  $("body").replaceChildren();
  $("save").hidden = !submit;
  $("save").textContent = label;
  form.onsubmit = e => {
    e.preventDefault();
    if (submit && submit() === false) return;
    dialog.close();
    render();
  };
  if (!dialog.open) dialog.showModal();
  return $("body");
}
function field(parent, title, value, options) {
  const label = node(parent,"label",title);
  const input = node(label,Array.isArray(options) ? "select" : "input","");
  if (Array.isArray(options)) options.forEach((text,i)=>input.add(new Option(text,i)));
  else input.type = options || "text";
  input.required = true;
  input.value = value;
  input.maxLength = 120;
  if (input.type === "text") input.pattern = ".*\\S.*";
  return input;
}
function edit(task) {
  const body = modal(task ? "Изменить квест" : "Свой квест",()=>{
    const data = {title:title.value.trim(), period:+period.value, due:due.value, gift:gift.value.trim()};
    if (task) Object.assign(task,data);
    else tasks.push(data);
  },task ? "Сохранить" : "Создать квест");
  const title = field(body,"Что сделать?",task?.title || "");
  title.placeholder = "Прочитать пять страниц";
  const period = field(body,"На какой срок?",task?.period ?? 0,journey ? horizons.map((h,i)=>h+" · "+rewards[i]+" XP") : horizons);
  const due = field(body,"Сделать до",task?.due || iso(day),"date");
  period.onchange = ()=>due.value = deadline(+period.value);
  const gift = field(body,"Чем себя порадовать?",task?.gift || "");
  gift.placeholder = "Полчаса с любимой игрой";
  gift.disabled = !!task?.received;
  node(body,"small",journey ? "Опыт зависит от срока. Подарок можно получить позже." : "За личный квест ты получишь свой подарок. Опыт дают квесты дня.");
  if (task) button(body,"Отменить квест",()=>{task.cancelled=true;task.repeat=[];dialog.close();render()},"link");
  title.focus();
}
function repeat(task) {
  const body = modal("Повторять по дням",()=>{
    task.repeat = boxes.flatMap((box,i)=>box.checked ? [(i+1)%7] : []);
  });
  node(body,"p",task.title+" · "+task.gift);
  node(body,"small","С завтрашнего дня в выбранные дни появится новый квест с тем же подарком. Сними все отметки, чтобы остановить повтор.");
  const boxes = ["Пн","Вт","Ср","Чт","Пт","Сб","Вс"].map((name,i)=>{
    const label = node(body,"label",name,"row");
    const box = node(label,"input","");
    box.type="checkbox";
    box.style.cssText="width:24px;margin:0;min-height:40px";
    box.checked = !!task.repeat?.includes((i+1)%7);
    return box;
  });
}
function giftCard(parent,t) {
  const card = node(parent,"div","","item");
  node(card,"b",t.gift,"gold");
  node(card,"small","За квест «"+t.title+"»");
  const row = node(card,"div","","row");
  button(row,"Подарил себе",()=>{t.received=iso(day);dialog.close();render()},"primary");
  button(row,"Напомнить позже",()=>{
    const d = new Date(day);
    d.setDate(d.getDate()+1);
    const body = modal("Когда напомнить?",()=>{t.remind=date.value});
    const date = field(body,"Дата",iso(d),"date");
    date.min = iso(d);
  });
  button(row,"Больше не напоминать",()=>{t.remind=null;dialog.close();render()},"link");
}
function render() {
  const xp = done.size*10 + personalXP(iso(day));
  const total = past + xp + days.reduce((sum,r)=>sum+personalXP(r.date),0);
  if (journey) renderPath(xp,total);
  else {
    rank = Math.max(rank,thresholds.findLastIndex(n=>total>=n));
    $("date").textContent = day.toLocaleDateString("ru",{weekday:"short",day:"numeric",month:"long"});
    $("level").textContent = "Уровень "+(rank+1)+" · "+names[rank]+" ›";
    $("score").textContent = "Сегодня +"+xp+" XP · Всего "+total+" XP";
    $("bar").hidden = rank===2;
    $("bar").max = thresholds[rank+1] || 60;
    $("bar").value = total;
    $("next").textContent = rank===2 ? "Открыты повторы с подарком" :
      "Ещё "+(thresholds[rank+1]-total)+" XP — "+(rank ? "повторы с подарком" : "закрепление квеста");
  }
  $("daily").replaceChildren();
  for (const name of actions) {
    const active = done.has(name);
    const b = button($("daily"),name,()=>{
      if (active) done.delete(name); else done.add(name);
      render();
      $("daily").children[actions.indexOf(name)].focus({preventScroll:true});
    },"quest");
    b.setAttribute("aria-pressed",active);
    node(b,"span",active ? "✓ Готово" : "+10 XP","gold");
  }
  const active = tasks.filter(t=>!t.finished&&!t.cancelled).sort((a,b)=>a.due.localeCompare(b.due));
  if (!active.includes(pinned)) pinned=undefined;
  $("focus").textContent = pinned ? "Фокус · "+pinned.title : "";
  $("tasks").replaceChildren();
  for (const t of active) {
    const card = node($("tasks"),"div","","item");
    node(card,"small",horizons[t.period]+" · до "+t.due.split("-").reverse().join("."));
    node(card,"b",t.title);
    node(card,"p","✦ "+t.gift,"gold");
    const row = node(card,"div","","row");
    button(row,journey ? "✓ Выполнить · +"+rewards[t.period]+" XP" : "Готово",()=>{
      t.finished=iso(day);
      t.remind=iso(day);
      render();
      if (!t.received) {
        const body = dialog.open ? $("body") : modal(journey ? "Получилось! +"+rewards[t.period]+" XP" : "Получилось!");
        giftCard(body,t);
      }
    },"primary");
    button(row,"Изменить",()=>edit(t));
    if (journey ? rank>=3 : rank) button(row,pinned===t?"Открепить":"Закрепить",()=>{pinned=pinned===t?undefined:t;render()},"link");
    if (journey ? rank>=3 : rank===2) button(row,t.repeat?.length?"Дни повтора":"Повторять",()=>repeat(t),"link");
  }
  const waiting = tasks.filter(t=>t.finished&&!t.received);
  $("all").textContent = "Мои награды · "+waiting.length;
  $("rewards").replaceChildren();
  const due = waiting.filter(t=>t.remind&&t.remind<=iso(day));
  if (due.length===1) giftCard($("rewards"),due[0]);
  if (due.length>1) button($("rewards"),"Ждут подарки · "+due.length,()=>$("all").click());
}
$("add").onclick = ()=>edit();
$("close").onclick = ()=>dialog.close();
$("level").onclick = ()=>{
  if (journey) return showMap();
  const body = modal("Карта возможностей");
  ["Свои квесты и подарки","Закрепить главное дело","Повторять квест с подарком"].forEach((text,i)=>{
    const row=node(body,"div","","item");
    node(row,"b",(i+1)+" · "+names[i]+" · "+thresholds[i]+" XP",i<=rank?"gold":"");
    node(row,"p",text+(i<=rank?" · открыто":""));
  });
  node(body,"small","При отмене отметки опыт уменьшается. Открытые возможности остаются.");
};
$("all").onclick = ()=>{
  const body=modal("Мои награды");
  for (const t of tasks.filter(t=>t.finished&&!t.received)) giftCard(body,t);
  if (!body.children.length) node(body,"p","Здесь появятся подарки за выполненные квесты.");
};
$("history").onclick = ()=>{
  const body=modal("История");
  for (const t of tasks.filter(t=>t.finished||t.cancelled||t.received).reverse()) {
    const card=node(body,"div","","item");
    node(card,"b",t.title);
    node(card,"small",t.cancelled?"Отменено":t.finished?"Готово · "+t.finished:"В работе");
    node(card,"p",t.gift+(t.received?" · получено "+t.received:""),"gold");
    if (t.finished) button(card,"Вернуть в работу",()=>{t.finished=null;dialog.close();render()});
    if (t.repeat?.length) button(card,"Дни повтора",()=>repeat(t));
  }
  if (!body.children.length) node(body,"p","Здесь появятся завершённые квесты.");
};
$("tomorrow").onclick = ()=>{
  if (journey) advanceDay();
  past+=done.size*10;
  done.clear();
  day.setDate(day.getDate()+1);
  for (const t of tasks.filter(t=>t.repeat?.includes(day.getDay()))) {
    tasks.push({title:t.title,gift:t.gift,due:iso(day),period:0});
  }
  render();
};
$("reset").onclick=()=>location.reload();
render();
