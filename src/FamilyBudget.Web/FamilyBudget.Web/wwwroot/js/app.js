async function fetchJSON(url, options = {}) {
    const res = await fetch(url, Object.assign({ headers: { 'Content-Type': 'application/json' } }, options));
    if (!res.ok) { try { const p = await res.json(); alert(p.title || 'Грешка'); } catch { }; throw new Error('Bad request'); }
    return res.json();
}

(async function () {
    const body = document.getElementById('lt-body');
    if (body) {
        const items = await fetchJSON('/api/transactions?take=5');
        body.innerHTML = '';
        items.forEach(t => {
            const d = new Date(t.date);
            const tr = document.createElement('tr');
            tr.innerHTML = `<td>${d.toLocaleDateString()}</td><td></td><td></td><td>${Number(t.amount).toFixed(2)}</td>`;
            tr.children[1].textContent = t.accountName;
            tr.children[2].textContent = t.categoryName;
            body.appendChild(tr);
        });
    }
    const canvas = document.getElementById('balanceChart');
    if (canvas && window.Chart) {
        const s = await fetchJSON('/api/stats/monthly-balance?months=6');
        new Chart(canvas.getContext('2d'), {
            type: 'line',
            data: { labels: s.labels, datasets: [{ label: 'Баланс', data: s.values }] },
            options: { responsive: true }
        });
    }
})();