<?php
?><!doctype html>
<html lang="bg">
<head>
  <meta charset="utf-8">
  <title>Месечни отчети</title>
  <meta name="viewport" content="width=device-width,initial-scale=1">
  <style>
    :root{
      --accent:#d63384; --accent2:#f3c1d8; --ok:#2e7d32; --bg:#fff7fb; --card:#fff; --text:#3a2f2f;
      --radius:18px;
    }
    body{margin:0;font-family:system-ui,-apple-system,"Segoe UI",Arial,sans-serif;background:var(--bg);color:var(--text)}
    .wrap{max-width:1100px;margin:24px auto;padding:0 16px}
    .card{background:var(--card);border-radius:var(--radius);box-shadow:0 10px 30px rgba(214,51,132,.15);padding:16px;margin-bottom:16px}
    .row{display:grid;grid-template-columns:repeat(4,minmax(160px,1fr));gap:12px;align-items:end}
    label{display:block;font-size:.9rem;opacity:.8;margin-bottom:.25rem}
    input,select,button{padding:10px;border-radius:12px;border:1px solid var(--accent2)}
    button{background:var(--accent);border:none;color:#fff;border-radius:999px;font-weight:700;box-shadow:0 8px 18px rgba(214,51,132,.25);cursor:pointer}
    button:hover{filter:brightness(.95)}
    .legend{display:flex;gap:16px;margin-top:8px}
    .dot{width:10px;height:10px;border-radius:50%}
    .dot.income{background:var(--ok)}
    .dot.expense{background:var(--accent)}
    h1{margin:8px 0 16px 0}
    canvas{max-height:460px}
  </style>
  <script src="https://cdn.jsdelivr.net/npm/chart.js@4"></script>
</head>
<body>
  <div class="wrap">
    <h1>Месечни отчети</h1>

    <div class="card">
      <div class="row">
        <div>
          <label>От дата</label>
          <input type="date" id="from">
        </div>
        <div>
          <label>До дата</label>
          <input type="date" id="to">
        </div>
        <div>
          <label>Сметка (ID по желание)</label>
          <input type="number" id="accountId" placeholder="(по избор)">
        </div>
        <div>
          <button id="btnLoad">Покажи</button>
        </div>
      </div>
    </div>

    <div class="card">
      <canvas id="chart"></canvas>
      <div class="legend">
        <div><span class="dot income"></span> Приходи</div>
        <div><span class="dot expense"></span> Разходи</div>
      </div>
    </div>
  </div>

  <script>
    function fmtDate(d){ return d.toISOString().slice(0,10); }
    const fromEl = document.getElementById('from');
    const toEl   = document.getElementById('to');
    const accEl  = document.getElementById('accountId');
    const btn    = document.getElementById('btnLoad');

    const end = new Date();
    const start = new Date(end.getFullYear(), end.getMonth()-11, 1);
    fromEl.value = fmtDate(start);
    toEl.value   = fmtDate(end);

    let chart;

    async function loadData(){
      const p = new URLSearchParams();
      if(fromEl.value) p.set('from', fromEl.value);
      if(toEl.value)   p.set('to',   toEl.value);
      if(accEl.value)  p.set('accountId', accEl.value);

      const res = await fetch('api/report_monthly.php?'+p.toString());
      if(!res.ok){ alert('Грешка при четене на данни'); return; }
      const rows = await res.json();
      const labels  = rows.map(r=>r.month);
      const income  = rows.map(r=>Number(r.income||0));
      const expense = rows.map(r=>Number(r.expense||0));

      drawChart(labels, income, expense);
    }

    function drawChart(labels, incomes, expenses){
      const ctx = document.getElementById('chart');
      if(chart) chart.destroy();
      chart = new Chart(ctx, {
        type: 'line',
        data: {
          labels,
          datasets: [
            {
              label: 'Приходи',
              data: incomes,
              borderColor: '#2e7d32',
              backgroundColor: 'rgba(46,125,50,.15)',
              tension:.25,
              fill:true
            },
            {
              label: 'Разходи',
              data: expenses,
              borderColor: '#d63384',
              backgroundColor: 'rgba(214,51,132,.12)',
              tension:.25,
              fill:true
            }
          ]
        },
        options: {
          responsive:true,
          maintainAspectRatio:false,
          interaction:{mode:'index', intersect:false},
          plugins:{
            legend:{display:false},
            tooltip:{callbacks:{
              label:(ctx)=>`${ctx.dataset.label}: ${Number(ctx.raw).toFixed(2)}`
            }}
          },
          scales:{
            y:{beginAtZero:true, ticks:{callback:(v)=>v.toFixed ? v.toFixed(0) : v}}
          }
        }
      });
    }

    btn.addEventListener('click', loadData);
    loadData();
  </script>
</body>
</html>
