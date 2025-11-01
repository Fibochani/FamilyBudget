<?php


function json_headers(): void {
    header('Content-Type: application/json; charset=utf-8');

    if (!empty($_SERVER['HTTP_ORIGIN'])) {
        $origin = $_SERVER['HTTP_ORIGIN'];
        if ($origin === 'http://localhost:5125' || $origin === 'https://localhost:5125') {
            header('Access-Control-Allow-Origin: ' . $origin);
            header('Vary: Origin');
        }
    }

    header('Cache-Control: no-store, no-cache, must-revalidate, max-age=0');
}

function get_param(string $key, $default = null) {
    if (!isset($_GET[$key])) return $default;
    $v = trim((string)$_GET[$key]);
    return ($v === '') ? $default : $v;
}

function send_json($data): void {
    json_headers();
    echo json_encode($data, JSON_UNESCAPED_UNICODE);
    exit;
}

function send_error(string $message, int $code = 400): void {
    http_response_code($code);
    json_headers();
    echo json_encode(['error' => $message], JSON_UNESCAPED_UNICODE);
    exit;
}
