# МА2 Version Manager

![Screenshot](screenshot.png)

Утилита для изменения версии grandMA2 внутри шоу-файла `.show.gz`

## Скачать

Скачать сборку под Windows можно в разделе [Releases](https://github.com/sysolyatin/MA2VersionManager/releases)

## Если хочется собрать руками из исходников:

```bash
dotnet publish Ma2VersionManager.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o publish
```

Готовый файл: `publish\Ma2VersionManager.exe`.

## Использование

1. Запустите `Ma2VersionManager.exe`.
2. Перетащите в окно шоу-файл `.show.gz` (или нажмите на область и выберите файл).
3. В окне отобразится текущая версия файла.
4. Введите новую версию, например `3.9.61.5`.
5. Нажмите «Сохранить...» — откроется диалог сохранения в папке исходного файла с именем вида `show-name-3-9-61-5.show.gz`.

Исходный шоу-файл не изменяется.

> Внимание! Приложение поставляется КАК ЕСТЬ! Я не отвечаю за его работу, за любые неполадки, которые могут возникнуть в вашем шоу при работе с этим приложением. Но всегда по возможности готов помочь, подсказать и исправить баги.

> Приложение можно использовать как угодно — редактировать, изменять под свои нужды, делиться с друзьями, писать на основе него инструменты для решения своих задач и так далее.
