# Как опубликовать (твои шаги)

Всё, что можно было собрать заранее, уже собрано: репозиторий инициализирован, коммиты сделаны,
тег `v0.1.0` создан, remote `origin` прописан. Публикация — твоё решение, поэтому последние шаги
за тобой. Ничего из этого не трогает ни папку игры, ни профиль Астры.

## Что уже готово

- Репозиторий: `C:\Users\Fallen_J2\Desktop\астра\Astra7DaysToDie` (ветка `main`, 5 коммитов).
- Тег `v0.1.0` на последнем коммите.
- Remote: `https://github.com/Fallen2j2/Astra7DaysToDie.git`.
- Версия `0.1.0` совпадает в трёх местах (`Astra7DaysToDie.csproj`, `astra-gi.toml`,
  `astra-item.toml`) — workflow это проверяет.
- Сборка и упаковка проверены: 0 предупреждений, 0 ошибок; `astra-gi.zip` содержит 48 файлов,
  все пути из `astra-gi.toml` на месте.

## Шаг 1. Создай пустой репозиторий на GitHub

`github.com/new` → имя **Astra7DaysToDie** → владелец **Fallen2j2** → **без** README, .gitignore и
лицензии (они уже есть в проекте) → Create.

## Шаг 2. Отправь коммиты и тег

Открой PowerShell в папке проекта и выполни (git лежит не на PATH — путь ниже полный):

```powershell
cd "C:\Users\Fallen_J2\Desktop\астра\Astra7DaysToDie"
& "C:\Program Files\Git\cmd\git.exe" push -u origin main
& "C:\Program Files\Git\cmd\git.exe" push origin v0.1.0
```

Git спросит логин GitHub. Если это первый push с этой машины — проще всего ввести логин и
**personal access token** вместо пароля (Settings → Developer settings → Personal access tokens →
Fine-grained, права `Contents: Read and write`). Либо настрой Git Credential Manager, если он у тебя
стоит.

## Шаг 3. Дождись релиза

Push тега `v*` запускает `.github/workflows/release.yml`. Он:

1. проверит, что тег, `.csproj` и оба `.toml` называют одну версию;
2. скачает SDK и фундамент (сверяя SHA-256);
3. соберёт (warnings = errors), уложит `astra-gi.zip`;
4. **заверит** zip подписью GitHub и приложит его к релизу тега.

Смотри вкладку **Actions** репозитория. Через пару минут в **Releases** появится `v0.1.0` с
`astra-gi.zip` и текстом из `RELEASE-NOTES.md`.

## Шаг 4. Установи из каталога

Теперь в Астре: вкладка **Игры** → 7 Days to Die → вставь адрес репозитория:

```
https://github.com/Fallen2j2/Astra7DaysToDie
```

Астра возьмёт `astra-gi.zip` из последнего релиза и поставит его штатно. Замок по анти-читу здесь
проходит тот же путь, что и «из папки»: решение о риске остаётся за тобой.

## Если что-то не так

- **Релиз не появился** — открой Actions → последний run → посмотри, на каком шаге упал.
  Скинь мне шаг и текст ошибки, разберу.
- **Zip без аттестации не примут** — не прикладывай `astra-gi.zip` к релизу руками
  (`gh release create … astra-gi.zip`): у такого файла нет подписи workflow, каталог его
  отвергает. Только через push тега.
- **Меняешь что-то после релиза** — тег финален (Astra помнит zip по digest). Правка = новый
  тег: подними версию в трёх файлах, коммит, `git tag v0.1.1`, push тега.
