# CulinarySocial

Кулінарна соцмережа, де рецепти пишуть люди, а помічник Culinary Assistant підлаштовує їх під конкретну людину: алергени, дієту, продукти вдома й кількість порцій.

Кваліфікаційна робота на тему «Розробка соціальної мережі з модулем інтелектуальної адаптації рецептів».

## Можливості

- **Рецепти:** структуровані інгредієнти, кроки з фото й таймерами, перерахунок порцій, режим готування, друк.
- **Пошук:** за текстом (з одруківками), фільтрами, залишками в холодильнику, описом і фото.
- **Culinary Assistant:** заміна інгредієнта, адаптація під дієту, поради до порцій, запитання про рецепт, приватні «Мої версії».
- **Спільнота:** профілі, підписки, стрічка, відгуки з фото, коментарі, колекції, сповіщення.
- **Кухарі:** верифікація, блог, сети меню, фірмові рецепти, Студія зі статистикою.
- **Модерація й адміністрування:** скарги, санкції, повторна перевірка, журнал, ролі, довідники, налаштування ШІ.

## Технології

| Шар | Що використано |
| --- | --- |
| Бекенд | .NET 10, ASP.NET Core Web API, Clean Architecture, MediatR, FluentValidation, EF Core + Npgsql, JWT |
| База даних | PostgreSQL 18 (Docker), розширення `pg_trgm` |
| Фронтенд | React 19, TypeScript (strict), Vite, MUI, TanStack Query, React Router, TinyMCE, dnd-kit, Recharts |
| ШІ | OpenRouter; для розробки — тестовий режим без мережі |
| Тести | xUnit, Shouldly |

## Структура

```
backend/
  src/
    CulinarySocial.Domain          сутності й правила; не залежить ні від чого
    CulinarySocial.Application     сценарії (команди й запити), валідація, інтерфейси
    CulinarySocial.Infrastructure  PostgreSQL, файли, токени, OpenRouter
    CulinarySocial.Api             контролери, автентифікація, запуск
  tests/                           тести Domain і Application, зокрема правила архітектури
frontend/
  src/
    api/         запити до сервера й типи
    app/         маршрути, каркас сторінок
    components/  спільні елементи
    features/    можливості сайту, по папці на кожну
    pages/       сторінки
docker-compose.yml                 PostgreSQL і pgAdmin
```

## Запуск

Потрібні .NET SDK 10, Node.js LTS, Docker Desktop і `dotnet-ef` (`dotnet tool install --global dotnet-ef`). Команди — для PowerShell.

**1. База даних.** Скопіюйте `.env.example` у `.env`, впишіть паролі й запустіть:

```powershell
docker compose up -d
```

**2. Секрети бекенда.** Вони зберігаються поза репозиторієм, у user-secrets. З папки `backend`:

```powershell
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=culinarysocial;Username=culinary;Password=ПАРОЛЬ_З_ENV" --project src/CulinarySocial.Api
dotnet user-secrets set "Jwt:Secret" "ДОВГИЙ_ВИПАДКОВИЙ_РЯДОК" --project src/CulinarySocial.Api
```

| Ключ | Навіщо | Обов'язковий |
| --- | --- | --- |
| `ConnectionStrings:Default` | підключення до PostgreSQL | так |
| `Jwt:Secret` | підпис токенів, щонайменше 32 символи | так |
| `Admin:Email` | хто стане першим адміністратором після реєстрації та перезапуску | ні |
| `Google:ClientId` | вхід через Google | ні |
| `Assistant:ApiKey` | ключ OpenRouter; без нього працює лише тестовий режим | ні |
| `Demo:Password` | пароль демо-акаунтів | для демо-даних |
| `MediatR:LicenseKey` | ліцензія MediatR | ні |

**3. Міграції та бекенд** (<https://localhost:7180/swagger>):

```powershell
dotnet ef database update --project src/CulinarySocial.Infrastructure --startup-project src/CulinarySocial.Api -- --environment Development
dotnet run --project src/CulinarySocial.Api --launch-profile https
```

**4. Фронтенд** (<http://localhost:5173>). Для входу через Google скопіюйте `.env.example` у `.env.local` і впишіть `VITE_GOOGLE_CLIENT_ID`.

```powershell
cd ../frontend
npm install
npm run dev
```

**5. Демо-дані** (кухарі, рецепти, відгуки, черга модератора), за бажанням, з папки `backend`:

```powershell
dotnet run --project src/CulinarySocial.Api --launch-profile https -- --seed-demo
```

Culinary Assistant спершу працює в тестовому режимі. Справжній ШІ вмикається в адмін-панелі: «Culinary Assistant» → вимкнути «Тестовий режим».

## Перевірки

```powershell
cd backend
dotnet test
cd ../frontend
npm run lint
npm run build
```
