<?php
require __DIR__ . '/../config.php';

function db_connect()
{
    $server = DB_SERVER;
    $options = [
        'Database'               => DB_DATABASE,
        'CharacterSet'           => 'UTF-8',
        'TrustServerCertificate' => true,
    ];

    if (defined('USE_SQL_LOGIN') && USE_SQL_LOGIN) {
        $options['UID'] = DB_UID;
        $options['PWD'] = DB_PWD;
    }

    $conn = sqlsrv_connect($server, $options);
    if ($conn === false) {
        http_response_code(500);
        header('Content-Type: application/json; charset=utf-8');
        echo json_encode(['error' => 'DB connect failed', 'details' => sqlsrv_errors()], JSON_PRETTY_PRINT | JSON_UNESCAPED_UNICODE);
        exit;
    }
    return $conn;
}

function db_query($conn, $sql, array $params = [])
{
    $stmt = sqlsrv_query($conn, $sql, $params);
    if ($stmt === false) {
        http_response_code(500);
        header('Content-Type: application/json; charset=utf-8');
        echo json_encode([
            'error'   => 'Query failed',
            'sql'     => $sql,
            'details' => sqlsrv_errors()
        ], JSON_PRETTY_PRINT | JSON_UNESCAPED_UNICODE);
        exit;
    }
    return $stmt;
}
