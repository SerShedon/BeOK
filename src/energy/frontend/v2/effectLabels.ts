export const effectLabels: Record<string, string> = {
  ownPath: "Свой путь",
  momentum: "В ритме",
  screen: "Лимит экрана",
  tired: "Не выспался",
  rest: "Отдых",
  alcohol: "Алкоголь",
  indoors: "Без прогулки",
  walk: "Лёгкий шаг",
  stiff: "Без разминки",
  stretch: "Второй ветер",
  steps: "Дальний путь",
  workout: "Сила",
  music: "Ритм",
  talk: "Поддержка",
};

export const isDebuff = (k: string) => ["screen","tired","alcohol","indoors","stiff"].includes(k);
