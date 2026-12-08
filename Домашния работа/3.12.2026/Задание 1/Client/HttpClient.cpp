// Задание 1. Минимальный HTTP-клиент через TCP-сокеты.
// HTTP — текстовый протокол: собираем запрос строкой и читаем ответ как поток байтов.

#ifdef _WIN32
#define WIN32_LEAN_AND_MEAN
#include <winsock2.h>
#include <ws2tcpip.h>
#include <windows.h>
#pragma comment(lib, "ws2_32.lib")   // HTTP: библиотека Winsock для сокетов
typedef SOCKET socket_type;
typedef int socklen_type;
#else
#include <sys/types.h>
#include <sys/socket.h>
#include <netdb.h>
#include <unistd.h>
typedef int socket_type;
typedef socklen_t socklen_type;
#endif

#include <cctype>
#include <cstdlib>
#include <cstring>
#include <iostream>
#include <string>

// Закрывает сокет одинаково в Windows и Linux.
static void close_socket(socket_type s)
{
#ifdef _WIN32
    closesocket(s);
#else
    close(s);
#endif
}

// HTTP: тело может передаваться по частям (Transfer-Encoding: chunked).
// Собираем такие куски в один читаемый текст.
static std::string decode_chunked(const std::string& body)
{
    std::string result;
    size_t pos = 0;

    while (pos < body.size())
    {
        size_t eol = body.find("\r\n", pos);
        if (eol == std::string::npos)
        {
            break;
        }

        // HTTP: перед данными идёт размер куска в шестнадцатеричном виде.
        std::string sizeLine = body.substr(pos, eol - pos);
        size_t semicolon = sizeLine.find(';');
        if (semicolon != std::string::npos)
        {
            sizeLine = sizeLine.substr(0, semicolon);
        }

        size_t size = (size_t)std::strtoul(sizeLine.c_str(), nullptr, 16);
        if (size == 0)
        {
            break; // HTTP: кусок нулевой длины — тело закончилось
        }

        size_t start = eol + 2;
        if (start + size > body.size())
        {
            size = body.size() - start;
        }

        result.append(body, start, size);
        pos = start + size + 2; // пропускаем \r\n после данных
    }

    return result;
}

// Консоль Windows сама добавляет \r к каждому \n, поэтому убираем \r
// из текста ответа, иначе строки разъезжаются.
static std::string strip_cr(const std::string& text)
{
    std::string result;
    result.reserve(text.size());

    for (size_t i = 0; i < text.size(); i++)
    {
        if (text[i] != '\r')
        {
            result += text[i];
        }
    }

    return result;
}

int main()
{
#ifdef _WIN32
    // HTTP: в Windows перед работой с сокетами нужна инициализация Winsock.
    WSADATA wsaData;
    if (WSAStartup(MAKEWORD(2, 2), &wsaData) != 0)
    {
        std::cerr << "Не удалось запустить Winsock." << std::endl;
        return 1;
    }

    SetConsoleOutputCP(CP_UTF8); // чтобы русский текст выводился правильно
#endif

    const char* host = "example.com";
    const char* port = "80"; // HTTP: стандартный порт HTTP

    addrinfo hints;
    std::memset(&hints, 0, sizeof(hints));
    hints.ai_family = AF_UNSPEC;
    hints.ai_socktype = SOCK_STREAM; // HTTP: HTTP работает поверх TCP

    addrinfo* res = nullptr;
    if (getaddrinfo(host, port, &hints, &res) != 0)
    {
        std::cerr << "getaddrinfo failed: не удалось разрешить имя " << host << std::endl;
#ifdef _WIN32
        WSACleanup();
#endif
        return 1;
    }

    // HTTP: подключаемся по TCP к первому адресу, который принял соединение.
    socket_type sock = INVALID_SOCKET;

    for (addrinfo* p = res; p != nullptr; p = p->ai_next)
    {
        sock = socket(p->ai_family, p->ai_socktype, p->ai_protocol);
        if (sock == INVALID_SOCKET)
        {
            continue;
        }

        if (connect(sock, p->ai_addr, (socklen_type)p->ai_addrlen) == 0)
        {
            break;
        }

        close_socket(sock);
        sock = INVALID_SOCKET;
    }

    freeaddrinfo(res);

    if (sock == INVALID_SOCKET)
    {
        std::cerr << "connect failed: не удалось подключиться к " << host << ":" << port << std::endl;
#ifdef _WIN32
        WSACleanup();
#endif
        return 1;
    }

    std::cout << "Подключено к " << host << ":" << port << std::endl;

    // HTTP: формируем запрос строго по формату HTTP/1.1.
    std::string request =
        "GET / HTTP/1.1\r\n"       // HTTP: метод, путь, версия
        "Host: example.com\r\n"    // HTTP: обязательный заголовок для HTTP/1.1
        "Connection: close\r\n"    // HTTP: закроем TCP после ответа
        "\r\n";                    // HTTP: пустая строка — конец заголовков

    // HTTP: отправляем запрос на сервер.
    int sent = send(sock, request.c_str(), (int)request.size(), 0);
    if (sent <= 0)
    {
        std::cerr << "send failed: не удалось отправить запрос." << std::endl;
        close_socket(sock);
#ifdef _WIN32
        WSACleanup();
#endif
        return 1;
    }

    // HTTP: читаем ответ как поток байтов, пока сервер не закроет соединение.
    std::string response;
    char buffer[4096];
    int n;

    while ((n = recv(sock, buffer, (int)sizeof(buffer), 0)) > 0)
    {
        response.append(buffer, n);
    }

    close_socket(sock); // HTTP: закрываем TCP-соединение

    if (response.empty())
    {
        std::cerr << "Сервер закрыл соединение, не прислав ответ." << std::endl;
#ifdef _WIN32
        WSACleanup();
#endif
        return 1;
    }

    // HTTP: заголовки отделяются от тела пустой строкой \r\n\r\n.
    size_t split = response.find("\r\n\r\n");
    if (split == std::string::npos)
    {
        std::cerr << "В ответе не найдена граница заголовков и тела." << std::endl;
#ifdef _WIN32
        WSACleanup();
#endif
        return 1;
    }

    std::string head = response.substr(0, split);   // HTTP: статус-строка + заголовки
    std::string body = response.substr(split + 4);  // HTTP: тело ответа

    // HTTP: первая строка заголовков — статус-строка, например HTTP/1.1 200 OK.
    size_t firstEol = head.find("\r\n");
    std::string statusLine = (firstEol == std::string::npos) ? head : head.substr(0, firstEol);
    std::string headers = (firstEol == std::string::npos) ? "" : head.substr(firstEol + 2);

    std::cout << std::endl << "=== Статус-строка ===" << std::endl;
    std::cout << strip_cr(statusLine) << std::endl;

    std::cout << std::endl << "=== Заголовки ===" << std::endl;
    std::cout << strip_cr(headers) << std::endl;

    // HTTP: проверяем, не передано ли тело по частям.
    std::string lowerHead = head;
    for (size_t i = 0; i < lowerHead.size(); i++)
    {
        lowerHead[i] = (char)std::tolower((unsigned char)lowerHead[i]);
    }

    bool chunked = lowerHead.find("transfer-encoding: chunked") != std::string::npos;

    std::cout << std::endl << "=== Тело ответа ===" << std::endl;
    if (chunked)
    {
        std::cout << strip_cr(decode_chunked(body)) << std::endl;
    }
    else
    {
        std::cout << strip_cr(body) << std::endl;
    }

#ifdef _WIN32
    WSACleanup();
#endif

    std::cout << std::endl << "Нажмите Enter для выхода...";
    std::cin.get();

    return 0;
}
