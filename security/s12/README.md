# S12. DAST TempShare

Делала M3. Находки внесены в [общий реестр](../findings-register.md).

ZAP и API работают в отдельной сети Compose `dast` без выхода наружу, цель только `http://api:8080`. Маршруты ZAP берет из Swagger, анализ только пассивный. Скрипт каждый раз регистрирует тестового пользователя и загружает тестовый файл, пароль и токен никуда не сохраняются.

Запуск из корня репозитория: `./security/s12/run-dast.sh before` или `after`, нужны Docker и `.env` (раздел 10 [PROJECT.md](../../PROJECT.md)). Конфигурация: [compose.zap.yaml](compose.zap.yaml), [plan-anon.yaml](plan-anon.yaml), [plan-auth.yaml](plan-auth.yaml).

Покрытие с токеном: в обоих проходах ZAP запрашивает `/api/files/mine`, `/api/files/shared-with-me`, `/api/files/{id}/content` и `/api/files/{id}/recipients`. Без токена ожидается 401, с токеном 200. Оба прохода завершились без ошибок, те же коды видны в `manual.txt`.

## AVC-S12-01. Нет заголовка X-Content-Type-Options

- **До:** коммит `9da5a3c`, [результаты](evidence/before/), версии и образы в `run-info.txt`.
- **Сигнал:** ZAP 10021, Low. Без токена на `swagger.json` и входе, с токеном еще на `/api/files/mine`, `/api/files/shared-with-me` и загрузке файла.
- **Ручная проверка:** в `manual.txt` заголовка нет ни в ответе 200, ни в 401.
- **Решение:** подтвержден, исправляем. Сервис отдает файлы пользователей, и без `nosniff` браузер может сам определить тип файла по содержимому.
- **Исправление:** `Program.cs` добавляет `X-Content-Type-Options: nosniff` ко всем ответам, коммит `4dcf4fa`.
- **Тесты:** `SecurityHeadersTests` проверяет 401 без токена и скачивание файла владельцем. До исправления оба теста [упали](evidence/before/tests-before.trx), после исправления [прошли все 17](evidence/after/tests-after.trx).
- **После:** коммит `5df8700`, [результаты](evidence/after/). Сигнала 10021 нет ни в одном отчете, в `manual.txt` заголовок есть, коды 401 и 200 не изменились.
- **Ограничения:** анализ пассивный, пользователь один. Доступ к чужим файлам DAST не проверял, это проверяют `AccessControlTests` и [EC-02](../../EC-02-permission-owner-only.md).
