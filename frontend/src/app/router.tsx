import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from './layout/AppLayout'
import {
  HomePage,
  RecipesCatalogPage,
  RecipePage,
  ProfilePage,
  ChefsPage,
  BlogListPage,
  BlogPostPage,
  MenuSetsPage,
  MenuSetPage,
  CollectionPage,
  AssistantPage,
  LoginPage,
  RegisterPage,
  ForgotPasswordPage,
  ResetPasswordPage,
  ConfirmEmailPage,
  RulesPage,
  AboutPage,
  ForbiddenPage,
  NotFoundPage,
  FeedPage,
  RecipeEditorPage,
  StudioPage,
  BlogPostEditorPage,
  MenuSetEditorPage,
  MyCollectionsPage,
  MyVersionsPage,
  MyVersionPage,
  ShoppingListPage,
  NotificationsPage,
  SettingsPage,
  VerificationPage,
  ModerationPage,
  AdminPage,
} from './lazyPages'
import { RequireAccess } from './RequireAccess'
import { RouteErrorPage } from './RouteErrorPage'

/**
 * Маршрути з карти сторінок (24 сторінки/розділи).
 * Статичні сегменти (/recipes/new) мають пріоритет над параметрами (/recipes/:slug),
 * тому слова new та edit зарезервовані для slug.
 */
export const router = createBrowserRouter([
  {
    element: <AppLayout />,
    errorElement: <RouteErrorPage />,
    children: [
      {
        // Збій однієї сторінки: шапка й меню лишаються
        errorElement: <RouteErrorPage />,
        children: [
          // ---- Публічні ----
          { index: true, element: <HomePage /> },
          { path: 'recipes', element: <RecipesCatalogPage /> },
          { path: 'recipes/:slug', element: <RecipePage /> },
          { path: 'u/:username', element: <ProfilePage /> },
          { path: 'chefs', element: <ChefsPage /> },
          { path: 'blog', element: <BlogListPage /> },
          { path: 'blog/:slug', element: <BlogPostPage /> },
          { path: 'menus', element: <MenuSetsPage /> },
          { path: 'menus/:slug', element: <MenuSetPage /> },
          { path: 'collections/:id', element: <CollectionPage /> },
          { path: 'assistant', element: <AssistantPage /> },
          { path: 'login', element: <LoginPage /> },
          { path: 'register', element: <RegisterPage /> },
          { path: 'forgot-password', element: <ForgotPasswordPage /> },
          { path: 'reset-password', element: <ResetPasswordPage /> },
          { path: 'confirm-email', element: <ConfirmEmailPage /> },
          { path: 'rules', element: <RulesPage /> },
          { path: 'about', element: <AboutPage /> },
          { path: '403', element: <ForbiddenPage /> },

          // ---- Авторизовані ----
          {
            element: <RequireAccess access="auth" />,
            children: [
              { path: 'feed', element: <FeedPage /> },
              { path: 'recipes/new', element: <RecipeEditorPage /> },
              { path: 'recipes/:id/edit', element: <RecipeEditorPage /> },
              { path: 'studio', element: <StudioPage /> },
              { path: 'collections', element: <MyCollectionsPage /> },
              { path: 'my-versions', element: <MyVersionsPage /> },
              { path: 'my-versions/:id', element: <MyVersionPage /> },
              { path: 'shopping-list', element: <ShoppingListPage /> },
              { path: 'notifications', element: <NotificationsPage /> },
              { path: 'settings', element: <SettingsPage /> },
              { path: 'verification', element: <VerificationPage /> },
            ],
          },

          // ---- Кухарі ----
          {
            element: <RequireAccess access="chef" />,
            children: [
              { path: 'blog/new', element: <BlogPostEditorPage /> },
              { path: 'blog/:id/edit', element: <BlogPostEditorPage /> },
              { path: 'menus/new', element: <MenuSetEditorPage /> },
              { path: 'menus/:id/edit', element: <MenuSetEditorPage /> },
            ],
          },

          // ---- Модератор / адміністратор ----
          {
            element: <RequireAccess access="moderator" />,
            children: [{ path: 'moderation/*', element: <ModerationPage /> }],
          },
          {
            element: <RequireAccess access="admin" />,
            children: [{ path: 'admin/*', element: <AdminPage /> }],
          },

          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
])
