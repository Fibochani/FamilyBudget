async function getJSON(u) { const r = await fetch(u); if (!r.ok) throw new Error((await r.text()) || 'error'); return r.json(); }
function fmt(n) { return Number(n || 0).toFixed(2); }

(async function () {
    const accSel = document.getElementById('account');
    const fromEl = document.getElementById('from');
    const toEl = document.getElementById('to');
    const btn = document.getElementById('applyPeriod');
    const balEl = document.getElementById('balanceValue');

    const now = new Date();
    const to = new Date(now.getFullYear(), now.getMonth(), now.getDate());
    const from = new Date(to); from.setMonth(from.getMonth() - 5); from.setDate(1);
    fromEl.valueAsDate = from;
    toEl.valueAsDate = to;


    const accounts = await getJSON('/api/accounts');
    accSel.innerHTML = '';
    accounts.forEach(a => {
        const o = document.createElement('option');
        o.value = a.id; o.textContent = `${a.name}`;
        accSel.appendChild(o);
    });


    const ltBody = document.getElementById('lt-body');
    const last = await getJSON('/api/transactions?take=5');
    ltBody.innerHTML = ''; last.forEach(t => {
        const d = new Date(t.date);
        const tr = document.createElement('tr');
        tr.innerHTML = `<td>${d.toLocaleDateString()}</td><td>${t.accountName}</td><td>${t.categoryName}</td><td>${fmt(t.amount)}</td>`;
        ltBody.appendChild(tr);
    });


    const ctx = document.getElementById('balanceChart').getContext('2d');
    let chart;

    async function refresh(){
  const f = fromEl.value; const t = toEl.value; const aid = accSel.value;
  if(!f || !t) return;

  try {
    const bal = await getJSON(`/api/accounts/${aid}/balance`);
    balEl.textContent = fmt(bal.balance);
  } catch { balEl.textContent = '—'; }

  let labels=[], incomes=[], expenses=[];
  try {
    const data = await getJSON(`/api/stats/income-expense?from=${f}&to=${t}&accountId=${aid}`);
    labels = data.labels || [];
    incomes = (data.incomes || []).map(Number);
    expenses = (data.expenses || []).map(Number);
  } catch {}

  if (!labels.length) { labels = ['—']; incomes = [0]; expenses = [0]; }

  if(chart) chart.destroy();
  chart = new Chart(ctx, {
    type: 'bar',
    data: {
      labels,
      datasets: [
        { label:'Приходи', data: incomes, backgroundColor:'#2e7d32' },
        { label:'Разходи', data: expenses, backgroundColor:'#e91e63' }
      ]
    },
    options: {
      responsive:true,
      scales:{ x:{stacked:true}, y:{stacked:true, beginAtZero:true} },
      plugins:{ legend:{ position:'top' } }
    }
  });
}


    btn.addEventListener('click', refresh);
    accSel.addEventListener('change', refresh);
    refresh();
})();
