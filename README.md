# Штрих · Shtrih

**ИИ, который живёт не в чате, а прямо на рабочем столе.**

[**Попробовать в браузере / Try the interactive demo**](https://huggingface.co/spaces/DiChat-models/Shtrih-demo) · [**Скачать для Windows x64 / Download**](https://github.com/creategames027/shtrih/releases/latest) · [English](#english) · [Сообщить об ошибке / Feedback](https://github.com/creategames027/shtrih/issues)

В демоверсии можно отдать команду «помаши мне» или `dance` и увидеть реакцию персонажа. Она использует оригинальные веса мини-сетей в браузере, не управляет твоими реальными окнами или файлами.

![Штрих карабкается на окно — анимированная демонстрация на тестовом фоне](media/shtrih-demo.gif)

*Демонстрационная визуализация работы движений на тестовом фоне; не запись пользовательского рабочего стола.*

Экспериментальный проект. EXE бесплатный, пока без цифровой подписи. Перед использованием проверьте контрольную сумму из описания релиза.

**DiLab — AI desktop companion for Windows.**

Штрих — живой стикман на рабочем столе. Он двигается поверх настоящих окон, умеет карабкаться, выполнять команды и работать с файлами в выбранной папке. Собственный рисованный персонаж и анимации, без внешнего графического движка.

![Штрих](src/icon.png)

[Видео демонстрации на тестовом фоне](media/demo.mp4) (постановочная визуализация, не запись пользовательского рабочего стола).

## Возможности

- Прозрачный слой Windows, физика и анимации: ходьба, бег, прыжки, сальто, ползание, сон, танец.
- Два встроенных нейросетевых классификатора (264 353 и 772 параметра), работающих локально. Это не языковые модели; для диалога подключается выбранная LLM.
- Провайдеры: совместимые HTTP API, Gemini, OpenAI, Anthropic, LM Studio, Ollama, OpenRouter, Codex CLI и Claude Code. Доступность зависит от установленного клиента, модели и аккаунта.
- Автономный режим: **один запрос к LLM → одно движение → пауза → новый запрос**. Счётчики попыток и выполненных движений. При ошибке автономия останавливается; автоматические прогулки ограничены движениями.
- Команды файлов и окон выполняются через отдельные разрешения в приложении. Удаление в корзину Штриха и управление мышью по умолчанию выключены. Подтверждения можно включить в разделе «Доступ».
- MCP через stdio; запуск серверного режима: `Shtrih.exe --mcp`.

## Запуск

- Язык интерфейса (русский/English) переключается в разделе «Движение → Язык / Language» без перезапуска. Выбор сохраняется.

Windows 10/11 x64, .NET Framework 4.8. Скачай Shtrih.exe из Releases. Программа не требует установки Python или отдельного .NET SDK.

- **Ctrl + Alt + Пробел** — панель команд.
- **ПКМ по стикману** — меню.
- **Ctrl + Alt + Backspace** — остановка.
- Автономный режим: выбери внешнюю модель в разделе «Модель», затем включи «Автономно: каждое движение через модель» во вкладке «Движение». Учитывай расход лимитов провайдера.

Ключи API сохраняются локально с защитой Windows. Для внешней модели отправляются текст запроса и состояние персонажа; заголовки окон передаются только при соответствующей настройке в обычном режиме. Скриншоты и содержимое файлов не отправляются.

## Сборка из исходников

PowerShell в корне репозитория:

```powershell
.\src\build.ps1 -OutDir "$PWD\bin"
.\bin\Shtrih.exe --panel
```

Для переобучения встроенных сетей: Python 3, PyTorch, NumPy; запусти `python src/train.py`. Обучение использует описанные в скрипте сгенерированные варианты команд и симулированные состояния, а не датасет реальных диалогов.

Для быстрых проверок:

```powershell
.\src\build.ps1 -OutDir "$PWD\test" -Entry Shtrih.Test -TestFile "$PWD\test\Test.cs"
.\test\Test.exe --quick
```

В быстрых проверках используются только временные тестовые файлы. Полная проверка также создаёт тестовые окна и снимки интерфейса.

## English

[Try the browser demo](https://huggingface.co/spaces/DiChat-models/Shtrih-demo) without installing anything, or [download the current Windows release](https://github.com/creategames027/shtrih/releases/latest). The interactive demo runs the original small neural networks against a simulated desktop and cannot control your computer.

Shtrih is a Windows desktop companion by DiLab. A native transparent overlay animates an original stick figure around real desktop windows. Two small embedded neural networks handle short commands and movement selection; general language interaction uses a user-selected model provider. The optional autonomous mode makes a fresh model request for every movement, tracks requests and completed actions, and stops on errors. File, window and mouse operations are separately configurable. The project includes source code, reproducible training, a Windows executable and a silent animated demo on a synthetic test desktop.

Switch the interface between Russian and English in Motion → Язык / Language. The choice is applied immediately and saved.

Build on Windows with .NET Framework 4.8 and PowerShell using the commands above. Please open an issue to report reproducible bugs.
