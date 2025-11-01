<?php

require __DIR__ . '/../lib/db.php';
require __DIR__ . '/../lib/util.php';

$from      = get_param('from');
$to        = get_param('to');
$accountId = get_param('accountId');

if (!$to)   $to   = date('Y-m-d');
if (!$from) $from = date('Y-m-01', strtotime('-11 months', strtotime($to)));

$conn = db_connect();

$sql = "
SELECT
    YEAR(t.[Date])  AS y,
    MONTH(t.[Date]) AS m,
    SUM(CASE WHEN c.IsIncome = 1 THEN t.Amount ELSE 0 END) AS Income,
    SUM(CASE WHEN c.IsIncome = 0 THEN t.Amount ELSE 0 END) AS Expense
FROM Transactions t
JOIN Categories c ON c.Id = t.CategoryId
WHERE t.[Date] >= ? AND t.[Date] < DATEADD(DAY, 1, ?)
";
$params = [$from, $to];

if ($accountId !== null && $accountId !== '') {
    $sql .= " AND t.AccountId = ? ";
    $params[] = (int)$accountId;
}

$sql .= "
GROUP BY YEAR(t.[Date]), MONTH(t.[Date])
ORDER BY y, m
";

$stmt = db_query($conn, $sql, $params);

$rows = [];
while ($r = sqlsrv_fetch_array($stmt, SQLSRV_FETCH_ASSOC)) {
    $rows[] = [
        'month'   => sprintf('%04d-%02d', (int)$r['y'], (int)$r['m']),
        'income'  => (float)$r['Income'],
        'expense' => (float)$r['Expense'],
    ];
}

send_json($rows);
