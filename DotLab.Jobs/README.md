# Документация DotLab.Jobs

## Обзор

DotLab.Jobs - это система обработки фоновых заданий, построенная на базе Hangfire, которая организует автоматизированные рабочие процессы релизов. Система интегрируется с GitLab, Jira и Mattermost для управления полным жизненным циклом релиза от планирования до развертывания.

## Архитектура

Задания организованы в последовательный рабочий процесс с пронумерованными шагами, каждый из которых представляет определенную фазу в процессе релиза:

```
00. Инициализация → 01. Получение задач Jira → 02. Применение версии Jira → 03. Создание ветки релиза 
→ 04. Создание Merge Request → 05. Ожидание успешного MR → 06. Слияние ветки релиза 
→ 07. Закрытие задач Jira → 08. Закрытие версии Jira
```

Все задания релизов наследуются от `ReleaseJobBase<T>`, который предоставляет общую функциональность для:
- Управления состоянием релиза
- Связывания и планирования заданий
- Уведомлений Mattermost
- Обработки ошибок и логирования

## Категории заданий

### Основные задания рабочего процесса
Последовательные задания, которые обрабатывают релизы через полный жизненный цикл:

| Шаг | Задание | Описание | Документация |
|-----|---------|----------|--------------|
| 00 | [FetchPlannedReleasesJob](docs/FetchPlannedReleasesJob.md) | Обнаруживает запланированные релизы и инициализирует рабочий процесс | [📄](docs/FetchPlannedReleasesJob.md) |
| 01 | [FetchTasksReleaseJob](docs/FetchTasksReleaseJob.md) | Получает задачи Jira, связанные с релизом | [📄](docs/FetchTasksReleaseJob.md) |
| 02 | [ApplyVersionToTaskReleaseJob](docs/ApplyVersionToTaskReleaseJob.md) | Применяет информацию о версии к задачам Jira | [📄](docs/ApplyVersionToTaskReleaseJob.md) |
| 03 | [CreateReleaseBranchReleaseJob](docs/CreateReleaseBranchReleaseJob.md) | Создает ветки релизов в репозиториях GitLab | [📄](docs/CreateReleaseBranchReleaseJob.md) |
| 04 | [CreateMergeRequestReleaseJob](docs/CreateMergeRequestReleaseJob.md) | Создает merge request для веток релизов | [📄](docs/CreateMergeRequestReleaseJob.md) |
| 05 | [WaitForSuccessfulMergeRequestReleaseJob](docs/WaitForSuccessfulMergeRequestReleaseJob.md) | Отслеживает статус merge request до успешного завершения | [📄](docs/WaitForSuccessfulMergeRequestReleaseJob.md) |
| 06 | [MergeReleaseBranchReleaseJob](docs/MergeReleaseBranchReleaseJob.md) | Сливает одобренные ветки релизов | [📄](docs/MergeReleaseBranchReleaseJob.md) |
| 07 | [CloseJiraIssuesReleaseJob](docs/CloseJiraIssuesReleaseJob.md) | Закрывает связанные задачи Jira | [📄](docs/CloseJiraIssuesReleaseJob.md) |
| 08 | [CloseJiraVersionReleaseJob](docs/CloseJiraVersionReleaseJob.md) | Закрывает версию Jira и завершает релиз | [📄](docs/CloseJiraVersionReleaseJob.md) |

### Вспомогательные задания
Утилитарные задания, которые выполняются независимо:

| Задание | Описание | Документация |
|---------|----------|--------------|
| [CheckReleaseDeadlineJob](docs/CheckReleaseDeadlineJob.md) | Отслеживает сроки релизов и отправляет уведомления | [📄](docs/CheckReleaseDeadlineJob.md) |

## Диаграмма рабочего процесса

```mermaid
flowchart TD
    A[Запланированный релиз] --> B[FetchPlannedReleasesJob]
    B --> C[Создание треда в Mattermost]
    B --> D[FetchTasksReleaseJob]
    D --> E[ApplyVersionToTaskReleaseJob]
    E --> F[CreateReleaseBranchReleaseJob]
    F --> G[CreateMergeRequestReleaseJob]
    G --> H[WaitForSuccessfulMergeRequestReleaseJob]
    H --> I{MR одобрен?}
    I -->|Да| J[MergeReleaseBranchReleaseJob]
    I -->|Нет| H
    J --> K[CloseJiraIssuesReleaseJob]
    K --> L[CloseJiraVersionReleaseJob]
    L --> M[Релиз завершен]
    
    style A fill:#e1f5fe
    style M fill:#c8e6c9
    style I fill:#fff3e0
```

## Конфигурация

Задания настраиваются следующими атрибутами:
- `DisableConcurrentExecution`: Предотвращает множественные экземпляры одного задания
- `AutomaticRetry`: Настраивает поведение повторных попыток при сбоях
- `Queue`: Указывает очередь заданий ("dotlab-jobs")

## Обработка ошибок

Система включает комплексную обработку ошибок с:
- Механизмами автоматических повторных попыток
- Уведомлениями Mattermost при сбоях
- Подробным логированием для отладки
- Плавной деградацией при сбоях внешних сервисов

## Зависимости

- **Hangfire**: Планирование и обработка заданий
- **Entity Framework Core**: Операции с базой данных
- **DotLab.Gitlab**: Интеграция с GitLab API
- **DotLab.Jira**: Интеграция с Jira API
- **DotLab.Mattermost**: Уведомления Mattermost
- **Microsoft.Extensions.Logging**: Структурированное логирование

## Начало работы

1. Убедитесь, что база данных PostgreSQL запущена через Docker Compose
2. Настройте строки подключения и учетные данные внешних сервисов
3. Запустите проект API для инициализации панели Hangfire
4. Задания будут автоматически обрабатывать запланированные релизы по настроенному расписанию