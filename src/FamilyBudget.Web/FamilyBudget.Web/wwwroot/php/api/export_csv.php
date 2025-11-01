<?php
require __DIR__ . '/../lib/db.php';
require __DIR__ . '/../lib/util.php';

cors_allow();
json_headers();

$from = isset($_GET['from']) ? $_GET['from'] : date('Y-01-01');
$to   = isset($_GET['to'])   ? $_GET['to']   : date('Y-12-31');
$accountId = isset($_GET['accountId']) ? (int)$_GET['accountId'] : null;

header('Content-Type: text/csv; charset=utf-8');
header('Content-Disposition: attachment; filename="transactions.csv"');

$conn = db_connect();
$sql = "
SELECT t.[Date], a.Name AS Account, c.Name AS Category, t.Amount, t.Note
FROM Transactions t
JOIN Accounts a   ON a.Id = t.AccountId
JOIN Categories c ON c.Id = t.CategoryId
WHERE t.[Date] >= ? AND t.[Date] <= ?
  AND a.[UserId] = ?
" . ($accountId ? " AND a.Id = ? " : "") . "
ORDER BY t.[Date] DESC;";

$params = [$from, $to, get_current_user_id($conn)];
if ($accountId) $params[] = $accountId;
$stmt = db_query($conn, $sql, $params);

$out = fopen('php://output', 'w');
fputcsv($out, ['Date', 'Account', 'Category', 'Amount', 'Note']);

while ($r = sqlsrv_fetch_array($stmt, SQLSRV_FETCH_ASSOC)) {
    fputcsv($out, [
        $r['Date']->format('Y-m-d'),
        $r['Account'],
        $r['Category'],
        $r['Amount'],
        $r['Note']
    ]);
}

fclose($out);

function get_current_user_id($conn) {
    $r = db_query($conn, "SELECT TOP 1 [UserId] FROM Accounts ORDER BY [UserId]");
    $row = sqlsrv_fetch_array($r, SQLSRV_FETCH_ASSOC);
    return $row ? (int)$row['UserId'] : 0;
}
