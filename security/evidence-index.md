# Evidence Index

## Рассматриваемый кандидат

- Версия: `main` на `a3f565a811b4460a98acb8e5d82bb1f4c282dca4`, дерево чистое.
- Образ: `sha256:037c5ae9fba4b30eaf2ca10718e17a6337ceb665f07fe2efbf1fc31650ab5194`, файлы `Evidence/s11/image-id.txt` и `image-scan.json` в артефакте [прогона CI](https://github.com/liapina-e/rbpo-team-3-course/actions/runs/48760090698).
- Стенд: `docker-compose.yml`, для DAST сеть `dast` без выхода наружу ([S12](s12/README.md)).
- Реестр: [findings-register.md](findings-register.md).
- Решение: [release-decision.md](release-decision.md).

## Ключевые цепочки

| ID | Что подтверждаем | Свидетельство для кандидата | Вывод и ограничения |
| --- | --- | --- | --- |
| E-01 | T-01, T-02, SR-01, D-01. Доступ к содержимому только у владельца и получателя с действующим разрешением | `AccessControlTests`: без токена 401, посторонний 404, после отзыва 404, после окончания срока 404, владелец и получатель 200. `tests.trx` в артефакте CI | G-01 выполнено. Граница по секундам и перечень доступных файлов не проверены |
| E-02 | T-03, SR-02, D-02. Разрешениями распоряжается только владелец | [EC-02](../EC-02-permission-owner-only.md), `PermissionOwnershipTests`, `Grant_ByNonOwner_Returns404_AndGrantsNoAccess` в том же прогоне | G-02 выполнено. Параллельные запросы не проверялись |
| E-03 | T-04, SR-04, D-03. Поддельный токен отклоняется, ключа нет в репозитории | [EC-01](../EC-01-jwt-signing-key.md), F-01 и F-03 в [S09](s09/README.md). На кандидате проходят `Download_WithTokenSignedByWrongKey_Returns401` и `JwtValidationTests`. `Evidence/s09/` в артефакте: Semgrep 2 сигнала (F-02), Gitleaks в файлах 1 (F-04), в истории 5 (F-03, F-04) | G-03 выполнено. Сигналы те же, что в S09 после исправления. Правила S09 проверяют шаблоны, а не весь код |
| E-04 | T-05, SR-06, D-04. Загрузка не пишет вне хранилища и не перезаписывает чужой файл | `UploadStorageTests`: загрузка с `../../appsettings.json` создает один файл с GUID-именем внутри хранилища, вне его ничего не меняется, в метаданных `appsettings.json`. После загрузки carol с тем же именем `report.pdf` bob скачивает файл alice с прежним содержимым | G-04 выполнено. Проверка через тестовый хост, на PostgreSQL и в контейнере не гонялась |
| E-05 | Состав и уязвимости образа и зависимостей | Шаг S11 в CI на кандидате: `image.cdx.json`, `sca.json`, `image-scan.json`. Цепочка AVC-S11-01 для F-05 | F-05 закрыта. Записи по пакетам ОС разобраны в [F-06: варианты](release-decision.md#f-06-варианты), F-06 открыта |
| E-06 | Заголовки ответов, поведение API без токена и с токеном | AVC-S12-01 на `5df8700`, код API и Dockerfile совпадают с кандидатом. `SecurityHeadersTests` проходят в CI на кандидате | F-07 закрыта. Анализ пассивный, один пользователь |
| E-07 | T-02, SR-01 на PostgreSQL. Срок и посторонний на стенде, а не на InMemory из тестов | [run.sh](pg-check/run.sh), [result.txt](pg-check/result.txt). Стенд из `docker-compose.yml` на `395495b`, код API как в кандидате | Срок 30 с: bob до 200, после 404, carol 404, alice 200. Выдача со сроком `+00:00`, как в тестах, и без зоны дает 500, в логе `Kind=Local` и `Kind=Unspecified` (F-09). G-01 на PostgreSQL выполнено только для срока в UTC с `Z` |

## Пробелы и проверка воспроизводимости

- Почему понадобилась E-07: `AccessControlTests` гоняются на EF InMemory, а стенд работает на PostgreSQL. Npgsql пишет в `timestamp with time zone` только время в UTC, InMemory принимает любое. Значит, зеленые тесты не доказывают, что на стенде выдача и срок работают так же. Проверили на стенде: срок соблюдается, но выдача в формате из тестов падает.
- Пробелы: F-06 и F-09 открыты. SR-03 в части метаданных, SR-05 и SR-07 автотестами не покрыты.
- Как повторить: сборка, тесты, SAST, секреты и шаг S11 — раздел 10 [PROJECT.md](../PROJECT.md) и CI. DAST — `./security/s12/run-dast.sh after`. Ручной запуск Semgrep и Gitleaks — команды в [S09](s09/README.md). Проверка на PostgreSQL (E-07) — поднять стенд `docker compose up --build -d` и запустить `./security/pg-check/run.sh`, ожидаемые коды как в [result.txt](pg-check/result.txt).
- Что меняет вывод: любая правка кода, Dockerfile или CI. Тогда нужен новый прогон CI, а при изменении API еще и DAST.
