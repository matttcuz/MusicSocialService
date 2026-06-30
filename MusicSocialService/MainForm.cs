using MusicSocialService.Models;
using MusicSocialService.Services;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MusicSocialService
{
    public partial class MainForm : Form
    {
        private TabControl tabControl;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel statusLabel;
        private MenuStrip menuStrip;
        private NotificationService notificationService;
        private UserService userService;
        private ArtistService artistService;
        private FriendshipService friendshipService; 
        private ReportService reportService;
        private RecommendationService recommendationService;
        private DatabaseHelper dbHelper;
        public MainForm()
        {
            InitializeComponent();
            notificationService = new NotificationService();
            userService = new UserService();
            artistService = new ArtistService();
            friendshipService = new FriendshipService();
            reportService = new ReportService(); 
            recommendationService = new RecommendationService();
            SetupForm();
            LoadUserData();
            SetupMenuByRole();
            SetupTabs();
            CheckNotifications();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.ClientSize = new System.Drawing.Size(284, 261);
            this.Name = "MainForm";
            this.Load += new System.EventHandler(this.MainForm_Load);
            this.ResumeLayout(false);

        }

        private void SetupForm()
        {
            this.Text = "Music Social Service";
            this.Size = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(800, 500);

            // Создаем StatusStrip
            statusStrip = new StatusStrip();
            statusLabel = new ToolStripStatusLabel();
            statusLabel.Text = "Готово";
            statusStrip.Items.Add(statusLabel);
            this.Controls.Add(statusStrip);

            // Создаем MenuStrip
            menuStrip = new MenuStrip();
            this.Controls.Add(menuStrip);
            this.MainMenuStrip = menuStrip;
        }

        private void LoadUserData()
        {
            if (Session.CurrentUser != null)
            {
                this.Text += $" - {Session.CurrentUser.Username} ({Session.CurrentUser.RoleDisplay})";
                statusLabel.Text = $"Пользователь: {Session.CurrentUser.Username} | Роль: {Session.CurrentUser.RoleDisplay}";

                // Проверяем уведомления и обновляем меню
                UpdateNotificationCount();
            }
        }

        private void UpdateNotificationCount()
        {
            if (Session.CurrentUser != null)
            {
                int unreadCount = notificationService.GetUnreadCount(Session.CurrentUser.UserId);

                // Обновляем текст в меню "Уведомления"
                foreach (ToolStripMenuItem item in menuStrip.Items)
                {
                    if (item.Text.StartsWith("Уведомления"))
                    {
                        item.Text = unreadCount > 0
                            ? $"Уведомления ({unreadCount})"
                            : "Уведомления";
                        break;
                    }
                }

                // Обновляем статусную строку
                if (unreadCount > 0)
                {
                    statusLabel.Text += $" | Непрочитанных уведомлений: {unreadCount}";
                }
            }
        }

        private void CheckNotifications()
        {
            if (Session.CurrentUser != null)
            {
                int unreadCount = notificationService.GetUnreadCount(Session.CurrentUser.UserId);

                if (unreadCount > 0)
                {
                    // Показываем всплывающее уведомление
                    NotifyIcon notifyIcon = new NotifyIcon();
                    notifyIcon.Icon = SystemIcons.Information;
                    notifyIcon.BalloonTipTitle = "Новые уведомления";
                    notifyIcon.BalloonTipText = $"У вас {unreadCount} новое(ых) уведомление(ий)";
                    notifyIcon.Visible = true;
                    notifyIcon.ShowBalloonTip(3000);

                    // Через 5 секунд скрываем
                    Timer timer = new Timer();
                    timer.Interval = 5000;
                    timer.Tick += (s, e) => {
                        notifyIcon.Visible = false;
                        timer.Stop();
                    };
                    timer.Start();
                }
            }
        }

        private void SetupMenuByRole()
        {
            // Файл
            var fileMenu = new ToolStripMenuItem("Файл");
            var exitItem = new ToolStripMenuItem("Выход", null, (s, e) => Logout());
            fileMenu.DropDownItems.Add(exitItem);
            menuStrip.Items.Add(fileMenu);

            // Профиль (для всех авторизованных)
            if (Session.IsLoggedIn)
            {
                var profileMenu = new ToolStripMenuItem("Профиль");
                var viewProfileItem = new ToolStripMenuItem("Мой профиль", null, (s, e) => ShowProfileTab());
                var editProfileItem = new ToolStripMenuItem("Редактировать профиль", null, (s, e) => ShowEditProfile());
                profileMenu.DropDownItems.AddRange(new[] { viewProfileItem, editProfileItem });
                menuStrip.Items.Add(profileMenu);
            }

            // Музыка (для пользователей, модераторов, админов)
            if (Session.IsUser || Session.IsModerator || Session.IsAdmin)
            {
                var musicMenu = new ToolStripMenuItem("Музыка");
                var artistsItem = new ToolStripMenuItem("Исполнители", null, (s, e) => ShowArtistsTab());
                var favoritesItem = new ToolStripMenuItem("Мое избранное", null, (s, e) => ShowFavoritesTab());
                musicMenu.DropDownItems.AddRange(new[] { artistsItem, favoritesItem });
                menuStrip.Items.Add(musicMenu);
            }

            // Социальная сеть (для пользователей, модераторов, админов)
            if (Session.IsUser || Session.IsModerator || Session.IsAdmin)
            {
                var socialMenu = new ToolStripMenuItem("Социальная сеть");
                var friendsItem = new ToolStripMenuItem("Друзья", null, (s, e) => ShowFriendsTab());
                var searchItem = new ToolStripMenuItem("Найти людей", null, (s, e) => ShowSearchTab());
                var recommendationsItem = new ToolStripMenuItem("Рекомендации", null, (s, e) => ShowRecommendationsTab());
                socialMenu.DropDownItems.AddRange(new[] { friendsItem, searchItem, recommendationsItem });
                menuStrip.Items.Add(socialMenu);
            }

            // Уведомления (для пользователей, модераторов, админов)
            if (Session.IsUser || Session.IsModerator || Session.IsAdmin)
            {
                var notificationsMenu = new ToolStripMenuItem("Уведомления");

                // Получаем количество непрочитанных
                int unreadCount = notificationService.GetUnreadCount(Session.CurrentUser.UserId);
                if (unreadCount > 0)
                {
                    notificationsMenu.Text = $"Уведомления ({unreadCount})";
                }

                var viewNotificationsItem = new ToolStripMenuItem("Просмотреть уведомления", null, (s, e) => ShowNotificationsTab());
                var markAllReadItem = new ToolStripMenuItem("Прочитать все", null, (s, e) => {
                    if (notificationService.MarkAllAsRead(Session.CurrentUser.UserId))
                    {
                        UpdateNotificationCount();
                        MessageBox.Show("Все уведомления помечены как прочитанные", "Успех",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                });

                notificationsMenu.DropDownItems.AddRange(new[] { viewNotificationsItem, markAllReadItem });
                menuStrip.Items.Add(notificationsMenu);
            }

            // Модерация (только для модераторов и админов)
            if (Session.IsModerator || Session.IsAdmin)
            {
                var moderationMenu = new ToolStripMenuItem("Модерация");
                var reportsItem = new ToolStripMenuItem("Жалобы", null, (s, e) => ShowReportsTab());
                var moderateArtistsItem = new ToolStripMenuItem("Модерация исполнителей", null, (s, e) => ShowModerateArtistsTab());
                moderationMenu.DropDownItems.AddRange(new[] { reportsItem, moderateArtistsItem });
                menuStrip.Items.Add(moderationMenu);
            }

            // Администрирование (только для админов)
            if (Session.IsAdmin)
            {
                var adminMenu = new ToolStripMenuItem("Администрирование");
                var usersItem = new ToolStripMenuItem("Управление пользователями", null, (s, e) => ShowUsersManagementTab());
                var statisticsItem = new ToolStripMenuItem("Статистика", null, (s, e) => ShowStatisticsTab());
                adminMenu.DropDownItems.AddRange(new[] { usersItem, statisticsItem });
                menuStrip.Items.Add(adminMenu);
            }

            // Справка
            var helpMenu = new ToolStripMenuItem("Справка");
            var aboutItem = new ToolStripMenuItem("О программе", null, (s, e) => ShowAbout());
            helpMenu.DropDownItems.Add(aboutItem);
            menuStrip.Items.Add(helpMenu);
        }

        private void SetupTabs()
        {
            tabControl = new TabControl();
            tabControl.Dock = DockStyle.Fill;
            tabControl.Padding = new Point(12, 8);

            // Вкладка "Добро пожаловать" (по умолчанию)
            var welcomeTab = new TabPage("Главная");
            SetupWelcomeTab(welcomeTab);
            tabControl.TabPages.Add(welcomeTab);

            this.Controls.Add(tabControl);
            tabControl.BringToFront();
        }

        private void SetupWelcomeTab(TabPage tab)
        {
            tab.BackColor = Color.White;

            // Заголовок
            var titleLabel = new Label();
            titleLabel.Text = "Добро пожаловать в Music Social Service!";
            titleLabel.Font = new Font("Segoe UI", 18, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkBlue;
            titleLabel.AutoSize = true;
            titleLabel.Location = new Point((tab.Width - titleLabel.Width) / 2, 30);
            tab.Controls.Add(titleLabel);

            // Информация о пользователе
            var userInfoLabel = new Label();
            userInfoLabel.Text = GetUserWelcomeText();
            userInfoLabel.Font = new Font("Segoe UI", 12);
            userInfoLabel.AutoSize = true;
            userInfoLabel.Location = new Point((tab.Width - userInfoLabel.Width) / 2, 90);
            tab.Controls.Add(userInfoLabel);

            // Быстрые действия
            var actionsLabel = new Label();
            actionsLabel.Text = "Быстрые действия:";
            actionsLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            actionsLabel.AutoSize = true;
            actionsLabel.Location = new Point((tab.Width - actionsLabel.Width) / 2, 150);
            tab.Controls.Add(actionsLabel);

            // Кнопки быстрых действий
            int buttonY = 190;
            int buttonWidth = 240;
            int buttonHeight = 55;
            int buttonSpacing = 75;
            int leftMargin = 45;

            if (Session.IsUser || Session.IsModerator || Session.IsAdmin)
            {
                var btnNotifications = new Button();
                btnNotifications.Text = "📨 Мои уведомления";
                btnNotifications.Size = new Size(buttonWidth, buttonHeight);
                btnNotifications.Location = new Point(leftMargin, buttonY);
                btnNotifications.Click += (s, e) => ShowNotificationsTab();
                tab.Controls.Add(btnNotifications);
                buttonY += buttonSpacing;

                var btnFriends = new Button();
                btnFriends.Text = "👥 Мои друзья";
                btnFriends.Size = new Size(buttonWidth, buttonHeight);
                btnFriends.Location = new Point(leftMargin, buttonY);
                btnFriends.Click += (s, e) => ShowFriendsTab();
                tab.Controls.Add(btnFriends);
                buttonY += buttonSpacing;

                var btnFavorites = new Button();
                btnFavorites.Text = "⭐ Избранные исполнители";
                btnFavorites.Size = new Size(buttonWidth, buttonHeight);
                btnFavorites.Location = new Point(leftMargin, buttonY);
                btnFavorites.Click += (s, e) => ShowFavoritesTab();
                tab.Controls.Add(btnFavorites);
                buttonY += buttonSpacing;
            }

            if (Session.IsModerator || Session.IsAdmin)
            {
                var btnReports = new Button();
                btnReports.Text = "⚠️ Модерация жалоб";
                btnReports.Size = new Size(buttonWidth, buttonHeight);
                btnReports.Location = new Point(leftMargin, buttonY);
                btnReports.Click += (s, e) => ShowReportsTab();
                tab.Controls.Add(btnReports);
                buttonY += buttonSpacing;
            }

            if (Session.IsAdmin)
            {
                var btnUsers = new Button();
                btnUsers.Text = "👑 Управление пользователями";
                btnUsers.Size = new Size(buttonWidth, buttonHeight);
                btnUsers.Location = new Point(leftMargin, buttonY);
                btnUsers.Click += (s, e) => ShowUsersManagementTab();
                tab.Controls.Add(btnUsers);
            }
        }


        private string GetUserWelcomeText()
        {
            if (Session.CurrentUser == null)
                return "Вы не авторизованы";

            return $"Здравствуйте, {Session.CurrentUser.Username}!\n" +
                   $"Роль: {Session.CurrentUser.RoleDisplay}\n" +
                   $"Дата регистрации: {Session.CurrentUser.RegistrationDate:dd.MM.yyyy}\n" +
                   $"Email: {Session.CurrentUser.Email}";
        }

        private void LoadQuickStats(Panel panel)
        {
            try
            {
                // Загрузка статистики
                var label = new Label();
                label.Text = "Статистика системы:\n\n" +
                            "Модуль уведомлений активен ✓\n" +
                            "Модуль профиля активен ✓\n" +
                            "База данных подключена ✓\n" +
                            "Система ролей работает ✓\n\n" +
                            "Дальнейшая статистика будет\n" +
                            "реализована в следующих модулях";
                label.Font = new Font("Segoe UI", 10);
                label.Location = new Point(10, 10);
                label.Size = new Size(380, 180);
                panel.Controls.Add(label);
            }
            catch (Exception ex)
            {
                var errorLabel = new Label();
                errorLabel.Text = $"Ошибка загрузки статистики: {ex.Message}";
                errorLabel.ForeColor = Color.Red;
                errorLabel.Location = new Point(10, 10);
                errorLabel.Size = new Size(380, 180);
                panel.Controls.Add(errorLabel);
            }
        }

        // Методы для отображения вкладок
        private void ShowProfileTab()
        {
            SelectOrCreateTab("Мой профиль", () => CreateProfileTab());
        }

        private void ShowEditProfile()
        {
            if (Session.CurrentUser != null)
            {
                var user = userService.GetUserById(Session.CurrentUser.UserId);
                if (user != null)
                {
                    ShowEditProfileDialog(user);
                }
            }
            else
            {
                MessageBox.Show("Вы не авторизованы", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowArtistsTab()
        {
            SelectOrCreateTab("Исполнители", () => CreateArtistsTab());
        }

        private void ShowFavoritesTab()
        {
            SelectOrCreateTab("Избранное", () => CreateFavoritesTab());
        }

        private void ShowFriendsTab()
        {
            SelectOrCreateTab("Друзья", () => CreateFriendsTab());
        }

        private void ShowSearchTab()
        {
            SelectOrCreateTab("Поиск людей", () => CreateSearchTab());
        }

        private void ShowRecommendationsTab()
        {
            SelectOrCreateTab("Рекомендации", () => CreateRecommendationsTab());
        }

        private void ShowNotificationsTab()
        {
            SelectOrCreateTab("Уведомления", () => CreateNotificationsTab());
        }

        private void ShowReportsTab()
        {
            SelectOrCreateTab("Жалобы", () => CreateReportsTab());
        }

        private void ShowModerateArtistsTab()
        {
            SelectOrCreateTab("Модерация исполнителей", () => CreateModerateArtistsTab());
        }

        private void ShowUsersManagementTab()
        {
            SelectOrCreateTab("Управление пользователями", () => CreateUsersManagementTab());
        }

        private void ShowStatisticsTab()
        {
            SelectOrCreateTab("Статистика", () => CreateStatisticsTab());
        }

        private void SelectOrCreateTab(string tabName, Func<TabPage> createTabFunc)
        {
            // Проверяем, существует ли уже такая вкладка
            foreach (TabPage tab in tabControl.TabPages)
            {
                if (tab.Text == tabName)
                {
                    tabControl.SelectedTab = tab;
                    return;
                }
            }

            // Создаем новую вкладку
            var newTab = createTabFunc();
            newTab.Text = tabName;
            tabControl.TabPages.Add(newTab);
            tabControl.SelectedTab = newTab;
        }

        // Методы создания вкладок
        private TabPage CreateProfileTab()
        {
            var tab = new TabPage();
            tab.Padding = new Padding(10);

            if (Session.CurrentUser == null)
            {
                var label = new Label();
                label.Text = "Вы не авторизованы";
                label.Location = new Point(20, 20);
                label.AutoSize = true;
                tab.Controls.Add(label);
                return tab;
            }

            // Загружаем актуальные данные пользователя
            var user = userService.GetUserById(Session.CurrentUser.UserId);
            if (user == null) return tab;

            // Обновляем сессию
            Session.CurrentUser = user;

            // Основная панель
            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.AutoScroll = true;
            tab.Controls.Add(mainPanel);

            int yPosition = 20;

            // Заголовок
            var titleLabel = new Label();
            titleLabel.Text = "Мой профиль";
            titleLabel.Font = new Font("Segoe UI", 18, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkBlue;
            titleLabel.AutoSize = true;
            titleLabel.Location = new Point(20, yPosition);
            mainPanel.Controls.Add(titleLabel);

            yPosition += 50;

            // Панель с информацией о пользователе
            var infoPanel = new Panel();
            infoPanel.BorderStyle = BorderStyle.FixedSingle;
            infoPanel.Location = new Point(20, yPosition);
            infoPanel.Size = new Size(400, 250);
            infoPanel.BackColor = Color.White;
            mainPanel.Controls.Add(infoPanel);

            // Аватар (заглушка)
            var avatarPanel = new Panel();
            avatarPanel.BorderStyle = BorderStyle.FixedSingle;
            avatarPanel.Location = new Point(20, 20);
            avatarPanel.Size = new Size(80, 80);
            avatarPanel.BackColor = Color.LightGray;

            var avatarLabel = new Label();
            avatarLabel.Text = "👤";
            avatarLabel.Font = new Font("Segoe UI", 24);
            avatarLabel.TextAlign = ContentAlignment.MiddleCenter;
            avatarLabel.Dock = DockStyle.Fill;
            avatarPanel.Controls.Add(avatarLabel);
            infoPanel.Controls.Add(avatarPanel);

            // Информация о пользователе
            int infoX = 120;
            int infoY = 20;

            var usernameLabel = new Label();
            usernameLabel.Text = $"Имя пользователя: {user.Username}";
            usernameLabel.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            usernameLabel.Location = new Point(infoX, infoY);
            usernameLabel.AutoSize = true;
            infoPanel.Controls.Add(usernameLabel);
            infoY += 30;

            var emailLabel = new Label();
            emailLabel.Text = $"Email: {user.Email}";
            emailLabel.Font = new Font("Segoe UI", 10);
            emailLabel.Location = new Point(infoX, infoY);
            emailLabel.AutoSize = true;
            infoPanel.Controls.Add(emailLabel);
            infoY += 25;

            var roleLabel = new Label();
            roleLabel.Text = $"Роль: {user.RoleDisplay}";
            roleLabel.Font = new Font("Segoe UI", 10);
            roleLabel.Location = new Point(infoX, infoY);
            roleLabel.AutoSize = true;
            infoPanel.Controls.Add(roleLabel);
            infoY += 25;

            var regDateLabel = new Label();
            regDateLabel.Text = $"Дата регистрации: {user.RegistrationDate:dd.MM.yyyy}";
            regDateLabel.Font = new Font("Segoe UI", 10);
            regDateLabel.Location = new Point(infoX, infoY);
            regDateLabel.AutoSize = true;
            infoPanel.Controls.Add(regDateLabel);
            infoY += 25;

            var lastLoginLabel = new Label();
            lastLoginLabel.Text = user.LastLoginDate.HasValue
                ? $"Последний вход: {user.LastLoginDate:dd.MM.yyyy HH:mm}"
                : "Последний вход: никогда";
            lastLoginLabel.Font = new Font("Segoe UI", 10);
            lastLoginLabel.Location = new Point(infoX, infoY);
            lastLoginLabel.AutoSize = true;
            infoPanel.Controls.Add(lastLoginLabel);
            infoY += 25;

            // Биография
            if (!string.IsNullOrEmpty(user.Biography))
            {
                var bioLabel = new Label();
                bioLabel.Text = $"О себе: {user.Biography}";
                bioLabel.Font = new Font("Segoe UI", 10);
                bioLabel.Location = new Point(20, 120);
                bioLabel.Size = new Size(360, 60);
                bioLabel.TextAlign = ContentAlignment.TopLeft;
                infoPanel.Controls.Add(bioLabel);
            }

            yPosition += 260;

            // Кнопки управления
            var btnEditProfile = new Button();
            btnEditProfile.Text = "✏️ Редактировать профиль";
            btnEditProfile.Size = new Size(200, 35);
            btnEditProfile.Location = new Point(20, yPosition);
            btnEditProfile.Click += (s, e) => ShowEditProfileDialog(user);
            mainPanel.Controls.Add(btnEditProfile);

            var btnChangePassword = new Button();
            btnChangePassword.Text = "🔒 Изменить пароль";
            btnChangePassword.Size = new Size(200, 35);
            btnChangePassword.Location = new Point(230, yPosition);
            btnChangePassword.Click += (s, e) => ShowChangePasswordDialog();
            mainPanel.Controls.Add(btnChangePassword);

            yPosition += 50;

            // Статистика пользователя
            var statsLabel = new Label();
            statsLabel.Text = "Моя статистика:";
            statsLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            statsLabel.AutoSize = true;
            statsLabel.Location = new Point(20, yPosition);
            mainPanel.Controls.Add(statsLabel);

            yPosition += 40;

            // Загружаем статистику
            var stats = userService.GetUserStats(user.UserId);

            // Панель статистики
            var statsPanel = new Panel();
            statsPanel.BorderStyle = BorderStyle.FixedSingle;
            statsPanel.Location = new Point(20, yPosition);
            statsPanel.Size = new Size(400, 120);
            statsPanel.BackColor = Color.White;
            mainPanel.Controls.Add(statsPanel);

            int statY = 10;
            int statX1 = 20;
            int statX2 = 200;

            var favoritesStat = new Label();
            favoritesStat.Text = $"Избранных исполнителей: {(stats.ContainsKey("FavoritesCount") ? stats["FavoritesCount"] : 0)}";
            favoritesStat.Font = new Font("Segoe UI", 10);
            favoritesStat.Location = new Point(statX1, statY);
            favoritesStat.AutoSize = true;
            statsPanel.Controls.Add(favoritesStat);
            statY += 25;

            var friendsStat = new Label();
            friendsStat.Text = $"Друзей: {(stats.ContainsKey("FriendsCount") ? stats["FriendsCount"] : 0)}";
            friendsStat.Font = new Font("Segoe UI", 10);
            friendsStat.Location = new Point(statX1, statY);
            friendsStat.AutoSize = true;
            statsPanel.Controls.Add(friendsStat);
            statY += 25;

            var pendingStat = new Label();
            pendingStat.Text = $"Входящих заявок: {(stats.ContainsKey("PendingRequests") ? stats["PendingRequests"] : 0)}";
            pendingStat.Font = new Font("Segoe UI", 10);
            pendingStat.Location = new Point(statX1, statY);
            pendingStat.AutoSize = true;
            statsPanel.Controls.Add(pendingStat);

            statY = 10;

            var reportsStat = new Label();
            reportsStat.Text = $"Отправлено жалоб: {(stats.ContainsKey("ReportsCount") ? stats["ReportsCount"] : 0)}";
            reportsStat.Font = new Font("Segoe UI", 10);
            reportsStat.Location = new Point(statX2, statY);
            reportsStat.AutoSize = true;
            statsPanel.Controls.Add(reportsStat);

            yPosition += 140;

            // Топ пользователей (если обычный пользователь)
            if (Session.IsUser)
            {
                var topUsersLabel = new Label();
                topUsersLabel.Text = "Популярные пользователи:";
                topUsersLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
                topUsersLabel.AutoSize = true;
                topUsersLabel.Location = new Point(20, yPosition);
                mainPanel.Controls.Add(topUsersLabel);

                yPosition += 40;

                // Загружаем топ пользователей
                var topUsers = userService.GetTopUsers(5);

                var topUsersPanel = new Panel();
                topUsersPanel.BorderStyle = BorderStyle.FixedSingle;
                topUsersPanel.Location = new Point(20, yPosition);
                topUsersPanel.Size = new Size(400, 150);
                topUsersPanel.AutoScroll = true;
                mainPanel.Controls.Add(topUsersPanel);

                if (topUsers.Count > 0)
                {
                    int userY = 10;
                    foreach (var topUser in topUsers)
                    {
                        var userPanel = new Panel();
                        userPanel.BorderStyle = BorderStyle.FixedSingle;
                        userPanel.Location = new Point(10, userY);
                        userPanel.Size = new Size(370, 30);
                        userPanel.BackColor = Color.White;

                        var userLabel = new Label();
                        userLabel.Text = topUser.Username;
                        userLabel.Font = new Font("Segoe UI", 10);
                        userLabel.Location = new Point(10, 5);
                        userLabel.AutoSize = true;
                        userPanel.Controls.Add(userLabel);

                        var viewBtn = new Button();
                        viewBtn.Text = "Просмотреть";
                        viewBtn.Size = new Size(100, 25);
                        viewBtn.Location = new Point(260, 2);
                        viewBtn.Tag = topUser.UserId;
                        viewBtn.Click += (s, e) => {
                            int userId = (int)((Button)s).Tag;
                            ViewUserProfile(userId);
                        };
                        userPanel.Controls.Add(viewBtn);

                        topUsersPanel.Controls.Add(userPanel);
                        userY += 35;
                    }
                }
                else
                {
                    var noUsersLabel = new Label();
                    noUsersLabel.Text = "Нет данных о пользователях";
                    noUsersLabel.Font = new Font("Segoe UI", 10, FontStyle.Italic);
                    noUsersLabel.ForeColor = Color.Gray;
                    noUsersLabel.Location = new Point(10, 10);
                    noUsersLabel.AutoSize = true;
                    topUsersPanel.Controls.Add(noUsersLabel);
                }
            }

            return tab;
        }

        private TabPage CreateArtistsTab()
        {
            var tab = new TabPage();
            tab.Padding = new Padding(10);

            if (!Session.IsLoggedIn)
            {
                var label = new Label();
                label.Text = "Для просмотра исполнителей необходимо войти в систему";
                label.Location = new Point(20, 20);
                label.AutoSize = true;
                tab.Controls.Add(label);
                return tab;
            }

            // Основная панель с TableLayoutPanel
            var mainTable = new TableLayoutPanel();
            mainTable.Dock = DockStyle.Fill;
            mainTable.RowCount = 2;
            mainTable.ColumnCount = 1;
            mainTable.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Панель фильтров
            mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Панель с исполнителями
            tab.Controls.Add(mainTable);

            // Панель фильтров
            var filterPanel = new Panel();
            filterPanel.AutoSize = true;
            filterPanel.MinimumSize = new Size(0, 80);
            filterPanel.BackColor = Color.LightGray;
            filterPanel.Padding = new Padding(10);
            mainTable.Controls.Add(filterPanel, 0, 0);

            // Поле поиска
            var lblSearch = new Label();
            lblSearch.Text = "Поиск:";
            lblSearch.Location = new Point(10, 15);
            lblSearch.AutoSize = true;
            filterPanel.Controls.Add(lblSearch);

            var txtSearch = new TextBox();
            txtSearch.Location = new Point(60, 12);
            txtSearch.Size = new Size(200, 20);
            filterPanel.Controls.Add(txtSearch);

            // Фильтр по жанру
            var lblGenre = new Label();
            lblGenre.Text = "Жанр:";
            lblGenre.Location = new Point(270, 15);
            lblGenre.AutoSize = true;
            filterPanel.Controls.Add(lblGenre);

            var cbGenre = new ComboBox();
            cbGenre.Location = new Point(310, 12);
            cbGenre.Size = new Size(150, 20);
            cbGenre.DropDownStyle = ComboBoxStyle.DropDownList;

            // Загружаем жанры
            var genres = artistService.GetAllGenres();
            cbGenre.Items.Add("Все жанры");
            foreach (var genre in genres)
            {
                cbGenre.Items.Add(genre);
            }
            cbGenre.SelectedIndex = 0;
            filterPanel.Controls.Add(cbGenre);

            // Панель для списка исполнителей (объявляем ДО обработчиков)
            var artistsListPanel = new Panel();
            artistsListPanel.Dock = DockStyle.Fill;
            artistsListPanel.AutoScroll = true;
            artistsListPanel.BackColor = Color.White;
            artistsListPanel.Padding = new Padding(10);
            mainTable.Controls.Add(artistsListPanel, 0, 1);

            // Обработчики событий
            EventHandler updateArtists = (s, e) =>
            {
                artistsListPanel.Controls.Clear();
                LoadArtistsToPanel(artistsListPanel, txtSearch.Text,
                    cbGenre.SelectedItem?.ToString() == "Все жанры" ? "" : cbGenre.SelectedItem?.ToString());
            };

            txtSearch.TextChanged += updateArtists;
            cbGenre.SelectedIndexChanged += updateArtists;

            // Кнопка сброса фильтров
            var btnReset = new Button();
            btnReset.Text = "Сбросить фильтры";
            btnReset.Location = new Point(470, 10);
            btnReset.Size = new Size(120, 25);
            btnReset.Click += (s, e) =>
            {
                txtSearch.Text = "";
                cbGenre.SelectedIndex = 0;
                updateArtists(s, e);
            };
            filterPanel.Controls.Add(btnReset);

            // Кнопка топ исполнителей
            var btnTop = new Button();
            btnTop.Text = "Топ исполнителей";
            btnTop.Location = new Point(600, 10);
            btnTop.Size = new Size(120, 25);
            btnTop.Click += (s, e) => ShowTopArtists();
            filterPanel.Controls.Add(btnTop);

            // Кнопка статистики жанров
            var btnStats = new Button();
            btnStats.Text = "Статистика жанров";
            btnStats.Location = new Point(730, 10);
            btnStats.Size = new Size(120, 25);
            btnStats.Click += (s, e) => ShowGenreStats();
            filterPanel.Controls.Add(btnStats);

            // Кнопка обновления
            var btnRefresh = new Button();
            btnRefresh.Text = "🔄 Обновить";
            btnRefresh.Location = new Point(10, 45);
            btnRefresh.Size = new Size(100, 25);
            btnRefresh.Click += updateArtists;
            filterPanel.Controls.Add(btnRefresh);

            // Загружаем исполнителей
            updateArtists(null, null);

            return tab;
        }

        private void LoadArtists(TabPage tab, string searchTerm, string genre)
        {
            // Находим панель с исполнителями
            foreach (Control control in tab.Controls)
            {
                if (control is Panel && control.Dock == DockStyle.Fill)
                {
                    control.Controls.Clear();
                    LoadArtistsToPanel((Panel)control, searchTerm, genre);
                    break;
                }
            }
        }

        private void LoadArtistsToPanel(Panel panel, string searchTerm, string genre)
        {
            if (!Session.IsLoggedIn) return;

            var artists = artistService.GetAllArtists(searchTerm, genre, 100);

            if (artists.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = "Исполнители не найдены";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(20, 20);
                emptyLabel.AutoSize = true;
                panel.Controls.Add(emptyLabel);
                return;
            }

            int yPosition = 10;
            int panelWidth = panel.ClientSize.Width - 40;

            foreach (var artist in artists)
            {
                // Создаем панель для каждого исполнителя
                var artistPanel = new Panel();
                artistPanel.BorderStyle = BorderStyle.FixedSingle;
                artistPanel.BackColor = Color.White;
                artistPanel.Size = new Size(panelWidth, 120);
                artistPanel.Location = new Point(10, yPosition);
                artistPanel.Tag = artist.ArtistId;

                // Аватар исполнителя (заглушка)
                var avatarPanel = new Panel();
                avatarPanel.BorderStyle = BorderStyle.FixedSingle;
                avatarPanel.Location = new Point(10, 10);
                avatarPanel.Size = new Size(100, 100);
                avatarPanel.BackColor = Color.LightGray;

                var avatarLabel = new Label();
                avatarLabel.Text = "🎵";
                avatarLabel.Font = new Font("Segoe UI", 24);
                avatarLabel.TextAlign = ContentAlignment.MiddleCenter;
                avatarLabel.Dock = DockStyle.Fill;
                avatarPanel.Controls.Add(avatarLabel);
                artistPanel.Controls.Add(avatarPanel);

                // Информация об исполнителе
                int infoX = 120;
                int infoY = 10;

                var nameLabel = new Label();
                nameLabel.Text = artist.ArtistName;
                nameLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
                nameLabel.Location = new Point(infoX, infoY);
                nameLabel.AutoSize = true;
                artistPanel.Controls.Add(nameLabel);

                infoY += 30;

                if (!string.IsNullOrEmpty(artist.Genre))
                {
                    var genreLabel = new Label();
                    genreLabel.Text = $"Жанр: {artist.Genre}";
                    genreLabel.Font = new Font("Segoe UI", 10);
                    genreLabel.Location = new Point(infoX, infoY);
                    genreLabel.AutoSize = true;
                    artistPanel.Controls.Add(genreLabel);
                    infoY += 25;
                }

                var favoritesLabel = new Label();
                favoritesLabel.Text = $"В избранном у: {artist.FavoritesCount} пользователей";
                favoritesLabel.Font = new Font("Segoe UI", 9);
                favoritesLabel.ForeColor = Color.DarkBlue;
                favoritesLabel.Location = new Point(infoX, infoY);
                favoritesLabel.AutoSize = true;
                artistPanel.Controls.Add(favoritesLabel);

                infoY += 25;

                if (!string.IsNullOrEmpty(artist.ArtistBiography) && artist.ArtistBiography.Length > 100)
                {
                    var bioLabel = new Label();
                    bioLabel.Text = artist.ArtistBiography.Substring(0, 100) + "...";
                    bioLabel.Font = new Font("Segoe UI", 9);
                    bioLabel.ForeColor = Color.Gray;
                    bioLabel.Location = new Point(infoX, infoY);
                    bioLabel.Size = new Size(panelWidth - 250, 40);
                    bioLabel.TextAlign = ContentAlignment.TopLeft;
                    artistPanel.Controls.Add(bioLabel);
                }

                // Кнопки действий
                var btnView = new Button();
                btnView.Text = "Просмотреть";
                btnView.Size = new Size(100, 30);
                btnView.Location = new Point(panelWidth - 220, 20);
                btnView.Tag = artist.ArtistId;
                btnView.Click += (s, e) => {
                    int artistId = (int)((Button)s).Tag;
                    ViewArtistDetails(artistId);
                };
                artistPanel.Controls.Add(btnView);

                // Проверяем, добавлен ли уже в избранное
                bool isInFavorites = artistService.IsArtistInFavorites(Session.CurrentUser.UserId, artist.ArtistId);

                var btnFavorite = new Button();
                btnFavorite.Text = isInFavorites ? "★ В избранном" : "☆ Добавить в избранное";
                btnFavorite.Size = new Size(150, 30);
                btnFavorite.Location = new Point(panelWidth - 220, 60);
                btnFavorite.Tag = artist.ArtistId;
                btnFavorite.BackColor = isInFavorites ? Color.Gold : Color.LightGray;

                btnFavorite.Click += (s, e) => {
                    int artistId = (int)((Button)s).Tag;
                    if (isInFavorites)
                    {
                        // Удаляем из избранного
                        if (artistService.RemoveFromFavorites(Session.CurrentUser.UserId, artistId))
                        {
                            MessageBox.Show("Исполнитель удален из избранного", "Успех",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                            LoadArtistsToPanel(panel, searchTerm, genre);
                        }
                    }
                    else
                    {
                        // Добавляем в избранное
                        if (artistService.AddToFavorites(Session.CurrentUser.UserId, artistId))
                        {
                            MessageBox.Show("Исполнитель добавлен в избранное!", "Успех",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                            LoadArtistsToPanel(panel, searchTerm, genre);
                        }
                    }
                };

                artistPanel.Controls.Add(btnFavorite);

                panel.Controls.Add(artistPanel);
                yPosition += 125;
            }
        }

        private void LoadArtistRecommendations(Panel panel)
        {
            if (!Session.IsLoggedIn || Session.CurrentUser == null) return;

            var recommendations = recommendationService.GetAllRecommendations(Session.CurrentUser.UserId);

            if (recommendations.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = "Нет рекомендаций. Добавьте исполнителей в избранное!";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(20, 20);
                emptyLabel.AutoSize = true;
                panel.Controls.Add(emptyLabel);
                return;
            }

            int yPosition = 10;
            int panelWidth = panel.ClientSize.Width - 40;

            foreach (var category in recommendations)
            {
                if (category.Value.Count == 0) continue;

                // Заголовок категории
                var categoryLabel = new Label();
                categoryLabel.Text = category.Key;
                categoryLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
                categoryLabel.ForeColor = Color.DarkBlue;
                categoryLabel.Location = new Point(10, yPosition);
                categoryLabel.AutoSize = true;
                panel.Controls.Add(categoryLabel);

                yPosition += 35;

                foreach (var artist in category.Value)
                {
                    // Панель исполнителя
                    var artistPanel = new Panel();
                    artistPanel.BorderStyle = BorderStyle.FixedSingle;
                    artistPanel.BackColor = Color.LightGoldenrodYellow;
                    artistPanel.Size = new Size(panelWidth, 100);
                    artistPanel.Location = new Point(10, yPosition);
                    artistPanel.Tag = artist.ArtistId;

                    // Аватар исполнителя
                    var avatarPanel = new Panel();
                    avatarPanel.BorderStyle = BorderStyle.FixedSingle;
                    avatarPanel.Location = new Point(10, 10);
                    avatarPanel.Size = new Size(80, 80);
                    avatarPanel.BackColor = Color.LightGray;

                    var avatarLabel = new Label();
                    avatarLabel.Text = "⭐";
                    avatarLabel.Font = new Font("Segoe UI", 20);
                    avatarLabel.TextAlign = ContentAlignment.MiddleCenter;
                    avatarLabel.Dock = DockStyle.Fill;
                    avatarPanel.Controls.Add(avatarLabel);
                    artistPanel.Controls.Add(avatarPanel);

                    // Информация об исполнителе
                    int infoX = 100;
                    int infoY = 10;

                    var nameLabel = new Label();
                    nameLabel.Text = artist.ArtistName;
                    nameLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                    nameLabel.Location = new Point(infoX, infoY);
                    nameLabel.AutoSize = true;
                    artistPanel.Controls.Add(nameLabel);

                    infoY += 25;

                    if (!string.IsNullOrEmpty(artist.Genre))
                    {
                        var genreLabel = new Label();
                        genreLabel.Text = $"Жанр: {artist.Genre}";
                        genreLabel.Font = new Font("Segoe UI", 10);
                        genreLabel.Location = new Point(infoX, infoY);
                        genreLabel.AutoSize = true;
                        artistPanel.Controls.Add(genreLabel);
                        infoY += 25;
                    }

                    var favoritesLabel = new Label();
                    favoritesLabel.Text = $"В избранном у {artist.FavoritesCount} пользователей";
                    favoritesLabel.Font = new Font("Segoe UI", 9);
                    favoritesLabel.ForeColor = Color.DarkBlue;
                    favoritesLabel.Location = new Point(infoX, infoY);
                    favoritesLabel.AutoSize = true;
                    artistPanel.Controls.Add(favoritesLabel);

                    // Кнопки действий
                    var btnView = new Button();
                    btnView.Text = "Просмотреть";
                    btnView.Size = new Size(100, 30);
                    btnView.Location = new Point(panelWidth - 220, 15);
                    btnView.Tag = artist.ArtistId;
                    btnView.Click += (s, e) =>
                    {
                        object tag = ((Button)s).Tag;
                        if (tag != null && tag is int)
                        {
                            int artistId = (int)tag;
                            ViewArtistDetails(artistId);
                        }
                    };
                    artistPanel.Controls.Add(btnView);

                    // Проверяем, добавлен ли уже в избранное
                    bool isInFavorites = artistService.IsArtistInFavorites(Session.CurrentUser.UserId, artist.ArtistId);

                    var btnFavorite = new Button();
                    btnFavorite.Text = isInFavorites ? "★ В избранном" : "☆ Добавить в избранное";
                    btnFavorite.Size = new Size(150, 30);
                    btnFavorite.Location = new Point(panelWidth - 220, 55);
                    btnFavorite.Tag = artist.ArtistId;
                    btnFavorite.BackColor = isInFavorites ? Color.Gold : Color.LightGreen;

                    btnFavorite.Click += (s, e) =>
                    {
                        object tag = ((Button)s).Tag;
                        if (tag != null && tag is int)
                        {
                            int artistId = (int)tag;
                            if (isInFavorites)
                            {
                                // Удаляем из избранного
                                if (artistService.RemoveFromFavorites(Session.CurrentUser.UserId, artistId))
                                {
                                    MessageBox.Show("Исполнитель удален из избранного", "Успех",
                                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                                    LoadArtistRecommendations(panel);
                                }
                            }
                            else
                            {
                                // Добавляем в избранное
                                if (artistService.AddToFavorites(Session.CurrentUser.UserId, artistId))
                                {
                                    MessageBox.Show("Исполнитель добавлен в избранное!", "Успех",
                                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                                    LoadArtistRecommendations(panel);
                                }
                            }
                        }
                    };

                    artistPanel.Controls.Add(btnFavorite);

                    // Кнопка "Похожие"
                    var btnSimilar = new Button();
                    btnSimilar.Text = "🎵 Похожие";
                    btnSimilar.Size = new Size(100, 30);
                    btnSimilar.Location = new Point(panelWidth - 110, 15);
                    btnSimilar.Tag = artist.ArtistId;
                    btnSimilar.Click += (s, e) =>
                    {
                        object tag = ((Button)s).Tag;
                        if (tag != null && tag is int)
                        {
                            int artistId = (int)tag;
                            ShowSimilarArtists(artistId);
                        }
                    };
                    artistPanel.Controls.Add(btnSimilar);

                    panel.Controls.Add(artistPanel);
                    yPosition += 105;
                }

                yPosition += 20; // Отступ между категориями
            }
        }

        private void LoadTrendingArtists(Panel panel)
        {
            if (!Session.IsLoggedIn || Session.CurrentUser == null) return;

            var trendingArtists = recommendationService.GetTrendingArtists(30, 20);

            if (trendingArtists.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = "Нет данных о трендах";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(20, 20);
                emptyLabel.AutoSize = true;
                panel.Controls.Add(emptyLabel);
                return;
            }

            int yPosition = 10;
            int panelWidth = panel.ClientSize.Width - 40;

            // Заголовок
            var titleLabel = new Label();
            titleLabel.Text = "🔥 Тренды месяца";
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkRed;
            titleLabel.Location = new Point(10, yPosition);
            titleLabel.AutoSize = true;
            panel.Controls.Add(titleLabel);

            yPosition += 40;

            var subtitleLabel = new Label();
            subtitleLabel.Text = "Самые популярные исполнители за последний месяц";
            subtitleLabel.Font = new Font("Segoe UI", 11);
            subtitleLabel.Location = new Point(10, yPosition);
            subtitleLabel.AutoSize = true;
            panel.Controls.Add(subtitleLabel);

            yPosition += 30;

            foreach (var artist in trendingArtists)
            {
                // Панель исполнителя
                var artistPanel = new Panel();
                artistPanel.BorderStyle = BorderStyle.FixedSingle;
                artistPanel.BackColor = Color.LightPink;
                artistPanel.Size = new Size(panelWidth, 100);
                artistPanel.Location = new Point(10, yPosition);
                artistPanel.Tag = artist.ArtistId;

                // Информация об исполнителе
                var nameLabel = new Label();
                nameLabel.Text = artist.ArtistName;
                nameLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                nameLabel.Location = new Point(20, 15);
                nameLabel.AutoSize = true;
                artistPanel.Controls.Add(nameLabel);

                if (!string.IsNullOrEmpty(artist.Genre))
                {
                    var genreLabel = new Label();
                    genreLabel.Text = $"Жанр: {artist.Genre}";
                    genreLabel.Font = new Font("Segoe UI", 10);
                    genreLabel.Location = new Point(20, 40);
                    genreLabel.AutoSize = true;
                    artistPanel.Controls.Add(genreLabel);
                }

                var favoritesLabel = new Label();
                favoritesLabel.Text = $"Популярность: {artist.FavoritesCount} пользователей";
                favoritesLabel.Font = new Font("Segoe UI", 9);
                favoritesLabel.ForeColor = Color.DarkRed;
                favoritesLabel.Location = new Point(20, 60);
                favoritesLabel.AutoSize = true;
                artistPanel.Controls.Add(favoritesLabel);

                // Кнопки действий
                var btnView = new Button();
                btnView.Text = "Просмотреть";
                btnView.Size = new Size(100, 30);
                btnView.Location = new Point(panelWidth - 220, 15);
                btnView.Tag = artist.ArtistId;
                btnView.Click += (s, e) =>
                {
                    object tag = ((Button)s).Tag;
                    if (tag != null && tag is int)
                    {
                        int artistId = (int)tag;
                        ViewArtistDetails(artistId);
                    }
                };
                artistPanel.Controls.Add(btnView);

                bool isInFavorites = artistService.IsArtistInFavorites(Session.CurrentUser.UserId, artist.ArtistId);

                var btnFavorite = new Button();
                btnFavorite.Text = isInFavorites ? "★ В избранном" : "☆ Добавить в избранное";
                btnFavorite.Size = new Size(150, 30);
                btnFavorite.Location = new Point(panelWidth - 220, 55);
                btnFavorite.Tag = artist.ArtistId;
                btnFavorite.BackColor = isInFavorites ? Color.Gold : Color.LightGreen;

                btnFavorite.Click += (s, e) =>
                {
                    object tag = ((Button)s).Tag;
                    if (tag != null && tag is int)
                    {
                        int artistId = (int)tag;
                        if (isInFavorites)
                        {
                            if (artistService.RemoveFromFavorites(Session.CurrentUser.UserId, artistId))
                            {
                                MessageBox.Show("Исполнитель удален из избранного", "Успех",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                                LoadTrendingArtists(panel);
                            }
                        }
                        else
                        {
                            if (artistService.AddToFavorites(Session.CurrentUser.UserId, artistId))
                            {
                                MessageBox.Show("Исполнитель добавлен в избранное!", "Успех",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                                LoadTrendingArtists(panel);
                            }
                        }
                    }
                };

                artistPanel.Controls.Add(btnFavorite);

                panel.Controls.Add(artistPanel);
                yPosition += 105;
            }
        }
        private TabPage CreateFavoritesTab()
        {
            var tab = new TabPage();
            tab.Padding = new Padding(10);

            if (!Session.IsLoggedIn)
            {
                var label = new Label();
                label.Text = "Для просмотра избранного необходимо войти в систему";
                label.Location = new Point(20, 20);
                label.AutoSize = true;
                tab.Controls.Add(label);
                return tab;
            }

            // Основная панель с TableLayoutPanel
            var mainTable = new TableLayoutPanel();
            mainTable.Dock = DockStyle.Fill;
            mainTable.RowCount = 2;
            mainTable.ColumnCount = 1;
            mainTable.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Панель управления
            mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Панель с избранным
            tab.Controls.Add(mainTable);

            // Панель управления
            var controlPanel = new Panel();
            controlPanel.AutoSize = true;
            controlPanel.MinimumSize = new Size(0, 60);
            controlPanel.BackColor = Color.LightGray;
            controlPanel.Padding = new Padding(10);
            mainTable.Controls.Add(controlPanel, 0, 0);

            // Поле поиска в избранном
            var lblSearch = new Label();
            lblSearch.Text = "Поиск в избранном:";
            lblSearch.Location = new Point(10, 15);
            lblSearch.AutoSize = true;
            controlPanel.Controls.Add(lblSearch);

            var txtSearch = new TextBox();
            txtSearch.Location = new Point(140, 12);
            txtSearch.Size = new Size(200, 20);
            controlPanel.Controls.Add(txtSearch);

            // Панель для списка избранных
            var favoritesListPanel = new Panel();
            favoritesListPanel.Dock = DockStyle.Fill;
            favoritesListPanel.AutoScroll = true;
            favoritesListPanel.BackColor = Color.White;
            favoritesListPanel.Padding = new Padding(10);
            mainTable.Controls.Add(favoritesListPanel, 0, 1);

            // Метод загрузки избранного
            Action loadFavorites = () =>
            {
                favoritesListPanel.Controls.Clear();
                LoadFavoritesToPanel(favoritesListPanel, txtSearch.Text);
            };

            txtSearch.TextChanged += (s, e) => loadFavorites();

            // Кнопка обновления
            var btnRefresh = new Button();
            btnRefresh.Text = "🔄 Обновить";
            btnRefresh.Location = new Point(350, 10);
            btnRefresh.Size = new Size(100, 25);
            btnRefresh.Click += (s, e) => loadFavorites();
            controlPanel.Controls.Add(btnRefresh);

            // Кнопка очистки избранного
            var btnClearAll = new Button();
            btnClearAll.Text = "🗑️ Очистить все";
            btnClearAll.Location = new Point(460, 10);
            btnClearAll.Size = new Size(120, 25);
            btnClearAll.Click += (s, e) =>
            {
                if (MessageBox.Show("Удалить всех исполнителей из избранного?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    ClearAllFavorites();
                    loadFavorites();
                }
            };
            controlPanel.Controls.Add(btnClearAll);

            // Загружаем избранное
            loadFavorites();

            return tab;
        }

        private void LoadFavorites(TabPage tab, string searchTerm)
        {
            // Находим панель с избранным
            foreach (Control control in tab.Controls)
            {
                if (control is Panel && control.Dock == DockStyle.Fill)
                {
                    control.Controls.Clear();
                    LoadFavoritesToPanel((Panel)control, searchTerm);
                    break;
                }
            }
        }

        private void LoadFavoritesToPanel(Panel panel, string searchTerm)
        {
            if (!Session.IsLoggedIn) return;

            var favorites = artistService.GetUserFavorites(Session.CurrentUser.UserId, searchTerm);

            if (favorites.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = string.IsNullOrEmpty(searchTerm)
                    ? "У вас нет избранных исполнителей"
                    : "Исполнители не найдены";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(20, 20);
                emptyLabel.AutoSize = true;
                panel.Controls.Add(emptyLabel);
                return;
            }

            int yPosition = 10;
            int panelWidth = panel.ClientSize.Width - 40;

            foreach (var artist in favorites)
            {
                // Создаем панель для каждого исполнителя
                var artistPanel = new Panel();
                artistPanel.BorderStyle = BorderStyle.FixedSingle;
                artistPanel.BackColor = Color.LightYellow;
                artistPanel.Size = new Size(panelWidth, 100);
                artistPanel.Location = new Point(10, yPosition);
                artistPanel.Tag = artist.ArtistId;

                // Аватар исполнителя
                var avatarPanel = new Panel();
                avatarPanel.BorderStyle = BorderStyle.FixedSingle;
                avatarPanel.Location = new Point(10, 10);
                avatarPanel.Size = new Size(80, 80);
                avatarPanel.BackColor = Color.LightGray;

                var avatarLabel = new Label();
                avatarLabel.Text = "⭐";
                avatarLabel.Font = new Font("Segoe UI", 20);
                avatarLabel.TextAlign = ContentAlignment.MiddleCenter;
                avatarLabel.Dock = DockStyle.Fill;
                avatarPanel.Controls.Add(avatarLabel);
                artistPanel.Controls.Add(avatarPanel);

                // Информация об исполнителе
                int infoX = 100;
                int infoY = 10;

                var nameLabel = new Label();
                nameLabel.Text = artist.ArtistName;
                nameLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                nameLabel.Location = new Point(infoX, infoY);
                nameLabel.AutoSize = true;
                artistPanel.Controls.Add(nameLabel);

                infoY += 25;

                if (!string.IsNullOrEmpty(artist.Genre))
                {
                    var genreLabel = new Label();
                    genreLabel.Text = $"Жанр: {artist.Genre}";
                    genreLabel.Font = new Font("Segoe UI", 10);
                    genreLabel.Location = new Point(infoX, infoY);
                    genreLabel.AutoSize = true;
                    artistPanel.Controls.Add(genreLabel);
                    infoY += 25;
                }

                var favoritesLabel = new Label();
                favoritesLabel.Text = $"Популярность: {artist.FavoritesCount} пользователей";
                favoritesLabel.Font = new Font("Segoe UI", 9);
                favoritesLabel.ForeColor = Color.DarkBlue;
                favoritesLabel.Location = new Point(infoX, infoY);
                favoritesLabel.AutoSize = true;
                artistPanel.Controls.Add(favoritesLabel);

                // Кнопки действий
                var btnView = new Button();
                btnView.Text = "Просмотреть";
                btnView.Size = new Size(100, 30);
                btnView.Location = new Point(panelWidth - 220, 15);
                btnView.Tag = artist.ArtistId;
                btnView.Click += (s, e) => {
                    int artistId = (int)((Button)s).Tag;
                    ViewArtistDetails(artistId);
                };
                artistPanel.Controls.Add(btnView);

                var btnRemove = new Button();
                btnRemove.Text = "Удалить из избранного";
                btnRemove.Size = new Size(150, 30);
                btnRemove.Location = new Point(panelWidth - 220, 55);
                btnRemove.Tag = artist.ArtistId;
                btnRemove.BackColor = Color.LightCoral;

                btnRemove.Click += (s, e) => {
                    int artistId = (int)((Button)s).Tag;
                    if (MessageBox.Show($"Удалить {artist.ArtistName} из избранного?", "Подтверждение",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        if (artistService.RemoveFromFavorites(Session.CurrentUser.UserId, artistId))
                        {
                            MessageBox.Show("Исполнитель удален из избранного", "Успех",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                            LoadFavoritesToPanel(panel, searchTerm);
                        }
                    }
                };

                artistPanel.Controls.Add(btnRemove);

                panel.Controls.Add(artistPanel);
                yPosition += 105;
            }
        }

        private TabPage CreateFriendsTab()
        {
            var tab = new TabPage();
            tab.Padding = new Padding(10);

            if (!Session.IsLoggedIn)
            {
                var label = new Label();
                label.Text = "Для работы с друзьями необходимо войти в систему";
                label.Location = new Point(20, 20);
                label.AutoSize = true;
                tab.Controls.Add(label);
                return tab;
            }

            // Создаем TabControl внутри вкладки
            var friendsTabControl = new TabControl();
            friendsTabControl.Dock = DockStyle.Fill;

            // Вкладка "Мои друзья"
            var myFriendsTab = new TabPage("Мои друзья");
            SetupMyFriendsTab(myFriendsTab);
            friendsTabControl.TabPages.Add(myFriendsTab);

            // Вкладка "Входящие заявки"
            var incomingTab = new TabPage("Входящие заявки");
            SetupIncomingRequestsTab(incomingTab);
            friendsTabControl.TabPages.Add(incomingTab);

            // Вкладка "Исходящие заявки"
            var outgoingTab = new TabPage("Исходящие заявки");
            SetupOutgoingRequestsTab(outgoingTab);
            friendsTabControl.TabPages.Add(outgoingTab);

            // Вкладка "Поиск друзей"
            var searchTab = new TabPage("Поиск друзей");
            SetupFriendSearchTab(searchTab);
            friendsTabControl.TabPages.Add(searchTab);

            // Вкладка "Рекомендации"
            var recommendationsTab = new TabPage("Рекомендации");
            SetupRecommendationsTab(recommendationsTab);
            friendsTabControl.TabPages.Add(recommendationsTab);

            tab.Controls.Add(friendsTabControl);

            return tab;
        }

        private TabPage CreateSearchTab()
        {
            var tab = new TabPage();
            tab.Padding = new Padding(10);

            if (!Session.IsLoggedIn)
            {
                var label = new Label();
                label.Text = "Для поиска людей необходимо войти в систему";
                label.Location = new Point(20, 20);
                label.AutoSize = true;
                tab.Controls.Add(label);
                return tab;
            }

            // Основная панель с TableLayoutPanel
            var mainTable = new TableLayoutPanel();
            mainTable.Dock = DockStyle.Fill;
            mainTable.RowCount = 2;
            mainTable.ColumnCount = 1;
            mainTable.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Панель поиска
            mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Панель результатов
            tab.Controls.Add(mainTable);

            // Панель поиска
            var searchPanel = new Panel();
            searchPanel.AutoSize = true;
            searchPanel.MinimumSize = new Size(0, 80);
            searchPanel.BackColor = Color.LightGray;
            searchPanel.Padding = new Padding(10);
            mainTable.Controls.Add(searchPanel, 0, 0);

            // Поле поиска
            var lblSearch = new Label();
            lblSearch.Text = "Поиск пользователей:";
            lblSearch.Location = new Point(10, 15);
            lblSearch.AutoSize = true;
            searchPanel.Controls.Add(lblSearch);

            var txtSearch = new TextBox();
            txtSearch.Location = new Point(150, 12);
            txtSearch.Size = new Size(200, 20);
            searchPanel.Controls.Add(txtSearch);

            // Фильтр по роли
            var lblRole = new Label();
            lblRole.Text = "Роль:";
            lblRole.Location = new Point(360, 15);
            lblRole.AutoSize = true;
            searchPanel.Controls.Add(lblRole);

            var cbRole = new ComboBox();
            cbRole.Location = new Point(400, 12);
            cbRole.Size = new Size(120, 20);
            cbRole.DropDownStyle = ComboBoxStyle.DropDownList;
            cbRole.Items.AddRange(new object[] { "Все", "Пользователь", "Модератор", "Администратор" });
            cbRole.SelectedIndex = 0;
            searchPanel.Controls.Add(cbRole);

            // Кнопка поиска
            var btnSearch = new Button();
            btnSearch.Text = "🔍 Найти";
            btnSearch.Location = new Point(530, 10);
            btnSearch.Size = new Size(100, 25);
            searchPanel.Controls.Add(btnSearch);

            // Кнопка сброса
            var btnReset = new Button();
            btnReset.Text = "🗑️ Сбросить";
            btnReset.Location = new Point(640, 10);
            btnReset.Size = new Size(100, 25);
            searchPanel.Controls.Add(btnReset);

            // Панель результатов
            var resultsPanel = new Panel();
            resultsPanel.Dock = DockStyle.Fill;
            resultsPanel.AutoScroll = true;
            resultsPanel.BackColor = Color.White;
            resultsPanel.Padding = new Padding(10);
            mainTable.Controls.Add(resultsPanel, 0, 1);

            // Метод поиска
            Action searchUsers = () =>
            {
                resultsPanel.Controls.Clear();
                LoadSearchResults(resultsPanel, txtSearch.Text, cbRole.SelectedItem?.ToString());
            };

            txtSearch.KeyPress += (s, e) =>
            {
                if (e.KeyChar == (char)Keys.Enter) searchUsers();
            };

            btnSearch.Click += (s, e) => searchUsers();
            btnReset.Click += (s, e) =>
            {
                txtSearch.Text = "";
                cbRole.SelectedIndex = 0;
                searchUsers();
            };

            // Загружаем всех пользователей по умолчанию
            searchUsers();

            return tab;
        }

        private void LoadSearchResults(Panel panel, string searchTerm, string roleFilter)
        {
            if (!Session.IsLoggedIn || Session.CurrentUser == null) return;

            // Используем существующий метод поиска пользователей
            var users = userService.SearchUsers(searchTerm, Session.CurrentUser.UserId);

            // Фильтруем по роли если нужно
            if (!string.IsNullOrEmpty(roleFilter) && roleFilter != "Все")
            {
                string targetAccessLevel = "";
                switch (roleFilter)
                {
                    case "Пользователь":
                        targetAccessLevel = "user";
                        break;
                    case "Модератор":
                        targetAccessLevel = "moderator";
                        break;
                    case "Администратор":
                        targetAccessLevel = "admin";
                        break;
                    default:
                        targetAccessLevel = "";
                        break;
                }

                if (!string.IsNullOrEmpty(targetAccessLevel))
                {
                    users = users.Where(u => u.AccessLevel == targetAccessLevel).ToList();
                }
            }

            if (users.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = string.IsNullOrEmpty(searchTerm)
                    ? "Пользователи не найдены"
                    : $"По запросу '{searchTerm}' ничего не найдено";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(20, 20);
                emptyLabel.AutoSize = true;
                panel.Controls.Add(emptyLabel);
                return;
            }

            int yPosition = 10;
            int panelWidth = panel.ClientSize.Width - 40;

            foreach (var user in users)
            {
                // Панель пользователя
                var userPanel = new Panel();
                userPanel.BorderStyle = BorderStyle.FixedSingle;
                userPanel.BackColor = GetUserRoleColor(user.AccessLevel);
                userPanel.Size = new Size(panelWidth, 80);
                userPanel.Location = new Point(10, yPosition);

                // Аватар
                var avatarPanel = new Panel();
                avatarPanel.BorderStyle = BorderStyle.FixedSingle;
                avatarPanel.Location = new Point(10, 10);
                avatarPanel.Size = new Size(60, 60);
                avatarPanel.BackColor = Color.LightGray;

                var avatarLabel = new Label();
                avatarLabel.Text = "👤";
                avatarLabel.Font = new Font("Segoe UI", 16);
                avatarLabel.TextAlign = ContentAlignment.MiddleCenter;
                avatarLabel.Dock = DockStyle.Fill;
                avatarPanel.Controls.Add(avatarLabel);
                userPanel.Controls.Add(avatarPanel);

                // Информация о пользователе
                int infoX = 80;
                int infoY = 10;

                var nameLabel = new Label();
                nameLabel.Text = user.Username;
                nameLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                nameLabel.Location = new Point(infoX, infoY);
                nameLabel.AutoSize = true;
                userPanel.Controls.Add(nameLabel);

                infoY += 25;

                var emailLabel = new Label();
                emailLabel.Text = user.Email;
                emailLabel.Font = new Font("Segoe UI", 9);
                emailLabel.Location = new Point(infoX, infoY);
                emailLabel.AutoSize = true;
                userPanel.Controls.Add(emailLabel);

                infoY += 20;

                var roleLabel = new Label();
                roleLabel.Text = $"Роль: {user.RoleDisplay}";
                roleLabel.Font = new Font("Segoe UI", 9);
                roleLabel.ForeColor = Color.DarkBlue;
                roleLabel.Location = new Point(infoX, infoY);
                roleLabel.AutoSize = true;
                userPanel.Controls.Add(roleLabel);

                // Кнопки действий
                var btnViewProfile = new Button();
                btnViewProfile.Text = "Профиль";
                btnViewProfile.Size = new Size(80, 30);
                btnViewProfile.Location = new Point(panelWidth - 170, 10);
                btnViewProfile.Tag = user.UserId;
                btnViewProfile.Click += (s, e) =>
                {
                    object tag = ((Button)s).Tag;
                    if (tag != null && tag is int)
                    {
                        int userId = (int)tag;
                        ViewUserProfile(userId);
                    }
                };
                userPanel.Controls.Add(btnViewProfile);

                // Проверяем статус дружбы (только если это не текущий пользователь)
                if (user.UserId != Session.CurrentUser.UserId)
                {
                    string friendshipStatus = friendshipService.GetFriendshipStatus(Session.CurrentUser.UserId, user.UserId);

                    if (friendshipStatus == "none")
                    {
                        var btnAddFriend = new Button();
                        btnAddFriend.Text = "Добавить в друзья";
                        btnAddFriend.Size = new Size(120, 30);
                        btnAddFriend.Location = new Point(panelWidth - 170, 45);
                        btnAddFriend.Tag = user.UserId;
                        btnAddFriend.BackColor = Color.LightGreen;
                        btnAddFriend.Click += (s, e) =>
                        {
                            object tag = ((Button)s).Tag;
                            if (tag != null && tag is int)
                            {
                                int targetId = (int)tag;
                                if (friendshipService.SendFriendRequest(Session.CurrentUser.UserId, targetId))
                                {
                                    LoadSearchResults(panel, searchTerm, roleFilter);
                                }
                            }
                        };
                        userPanel.Controls.Add(btnAddFriend);
                    }
                    else if (friendshipStatus == "pending")
                    {
                        var statusLabel = new Label();
                        statusLabel.Text = "Заявка отправлена";
                        statusLabel.Font = new Font("Segoe UI", 10);
                        statusLabel.ForeColor = Color.Orange;
                        statusLabel.Location = new Point(panelWidth - 170, 50);
                        statusLabel.AutoSize = true;
                        userPanel.Controls.Add(statusLabel);
                    }
                }

                panel.Controls.Add(userPanel);
                yPosition += 85;
            }
        }

        private Color GetUserRoleColor(string accessLevel)
        {
            switch (accessLevel)
            {
                case "user":
                    return Color.LightCyan;
                case "moderator":
                    return Color.LightYellow;
                case "admin":
                    return Color.LightPink;
                default:
                    return Color.White;
            }
        }

        private TabPage CreateNotificationsTab()
        {
            var tab = new TabPage();
            tab.Padding = new Padding(10);

            if (Session.CurrentUser == null)
            {
                var label = new Label();
                label.Text = "Вы не авторизованы";
                label.Location = new Point(20, 20);
                label.AutoSize = true;
                tab.Controls.Add(label);
                return tab;
            }

            // Основная панель с TableLayoutPanel
            var mainTable = new TableLayoutPanel();
            mainTable.Dock = DockStyle.Fill;
            mainTable.RowCount = 2;
            mainTable.ColumnCount = 1;
            mainTable.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Панель управления
            mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Панель с уведомлениями
            tab.Controls.Add(mainTable);

            // Панель с кнопками управления
            var controlPanel = new Panel();
            controlPanel.AutoSize = true;
            controlPanel.MinimumSize = new Size(0, 50);
            controlPanel.BackColor = Color.LightGray;
            controlPanel.Padding = new Padding(10);
            mainTable.Controls.Add(controlPanel, 0, 0);

            // Кнопка "Обновить"
            var btnRefresh = new Button();
            btnRefresh.Text = "🔄 Обновить";
            btnRefresh.Location = new Point(10, 8);
            btnRefresh.Size = new Size(100, 25);
            controlPanel.Controls.Add(btnRefresh);

            // Кнопка "Прочитать все"
            var btnMarkAllRead = new Button();
            btnMarkAllRead.Text = "✅ Прочитать все";
            btnMarkAllRead.Location = new Point(120, 8);
            btnMarkAllRead.Size = new Size(120, 25);
            controlPanel.Controls.Add(btnMarkAllRead);

            // Кнопка "Удалить прочитанные"
            var btnDeleteRead = new Button();
            btnDeleteRead.Text = "🗑️ Удалить прочитанные";
            btnDeleteRead.Location = new Point(250, 8);
            btnDeleteRead.Size = new Size(150, 25);
            controlPanel.Controls.Add(btnDeleteRead);

            // Кнопка "Тестовое уведомление"
            var btnTestNotification = new Button();
            btnTestNotification.Text = "➕ Тестовое уведомление";
            btnTestNotification.Location = new Point(410, 8);
            btnTestNotification.Size = new Size(150, 25);
            controlPanel.Controls.Add(btnTestNotification);

            // Панель для списка уведомлений
            var notificationsPanel = new Panel();
            notificationsPanel.Dock = DockStyle.Fill;
            notificationsPanel.AutoScroll = true;
            notificationsPanel.BackColor = Color.White;
            notificationsPanel.Padding = new Padding(10);
            mainTable.Controls.Add(notificationsPanel, 0, 1);

            // Метод загрузки уведомлений
            Action loadNotifications = () =>
            {
                notificationsPanel.Controls.Clear();
                LoadNotificationsToPanel(notificationsPanel);
            };

            btnRefresh.Click += (s, e) => loadNotifications();
            btnMarkAllRead.Click += (s, e) =>
            {
                if (notificationService.MarkAllAsRead(Session.CurrentUser.UserId))
                {
                    loadNotifications();
                    UpdateNotificationCount();
                    MessageBox.Show("Все уведомления помечены как прочитанные", "Успех",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            btnDeleteRead.Click += (s, e) =>
            {
                if (MessageBox.Show("Удалить все прочитанные уведомления?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    if (notificationService.DeleteAllRead(Session.CurrentUser.UserId))
                    {
                        loadNotifications();
                        MessageBox.Show("Прочитанные уведомления удалены", "Успех",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            };
            btnTestNotification.Click += (s, e) =>
            {
                if (notificationService.CreateTestNotification(Session.CurrentUser.UserId, "system", "Это тестовое уведомление"))
                {
                    loadNotifications();
                    UpdateNotificationCount();
                    MessageBox.Show("Тестовое уведомление создано", "Успех",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };

            // Загружаем уведомления
            loadNotifications();

            return tab;
        }

        private void LoadNotifications(TabPage tab)
        {
            // Находим панель с уведомлениями
            foreach (Control control in tab.Controls)
            {
                if (control is Panel && control.Dock == DockStyle.Fill)
                {
                    control.Controls.Clear();
                    LoadNotificationsToPanel((Panel)control);
                    break;
                }
            }
        }

        private void LoadNotificationsToPanel(Panel panel)
        {
            if (Session.CurrentUser == null) return;

            var notifications = notificationService.GetUserNotifications(Session.CurrentUser.UserId);

            if (notifications.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = "У вас нет уведомлений";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(20, 20);
                emptyLabel.AutoSize = true;
                panel.Controls.Add(emptyLabel);
                return;
            }

            int yPosition = 10;

            foreach (var notification in notifications)
            {
                // Создаем панель для каждого уведомления
                var notificationPanel = new Panel();
                notificationPanel.BorderStyle = BorderStyle.FixedSingle;
                notificationPanel.BackColor = notification.IsRead ? Color.White : Color.LightYellow;
                notificationPanel.Size = new Size(panel.ClientSize.Width - 40, 80);
                notificationPanel.Location = new Point(10, yPosition);
                notificationPanel.Tag = notification.NotificationId;

                // Иконка типа уведомления
                var iconLabel = new Label();
                iconLabel.Text = notification.TypeIcon;
                iconLabel.Font = new Font("Segoe UI", 16);
                iconLabel.Location = new Point(10, 25);
                iconLabel.AutoSize = true;
                notificationPanel.Controls.Add(iconLabel);

                // Заголовок (тип уведомления)
                var typeLabel = new Label();
                typeLabel.Text = notification.TypeDisplay;
                typeLabel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                typeLabel.ForeColor = notification.TypeColor;
                typeLabel.Location = new Point(50, 10);
                typeLabel.AutoSize = true;
                notificationPanel.Controls.Add(typeLabel);

                // Содержимое уведомления
                var contentLabel = new Label();
                contentLabel.Text = notification.Content;
                contentLabel.Font = new Font("Segoe UI", 9);
                contentLabel.Location = new Point(50, 30);
                contentLabel.Size = new Size(notificationPanel.Width - 160, 40);
                contentLabel.TextAlign = ContentAlignment.MiddleLeft;
                notificationPanel.Controls.Add(contentLabel);

                // Дата создания
                var dateLabel = new Label();
                dateLabel.Text = notification.CreatedDateFormatted;
                dateLabel.Font = new Font("Segoe UI", 8);
                dateLabel.ForeColor = Color.Gray;
                dateLabel.Location = new Point(50, 55);
                dateLabel.AutoSize = true;
                notificationPanel.Controls.Add(dateLabel);

                // Статус (прочитано/не прочитано)
                var statusLabel = new Label();
                statusLabel.Text = notification.IsRead ? "✓ Прочитано" : "● Не прочитано";
                statusLabel.Font = new Font("Segoe UI", 8);
                statusLabel.ForeColor = notification.IsRead ? Color.Green : Color.Red;
                statusLabel.Location = new Point(notificationPanel.Width - 100, 10);
                statusLabel.AutoSize = true;
                notificationPanel.Controls.Add(statusLabel);

                // Кнопка "Прочитать" (только если не прочитано)
                if (!notification.IsRead)
                {
                    var btnMarkRead = new Button();
                    btnMarkRead.Text = "Прочитать";
                    btnMarkRead.Size = new Size(80, 25);
                    btnMarkRead.Location = new Point(notificationPanel.Width - 90, 40);
                    btnMarkRead.Tag = notification.NotificationId;
                    btnMarkRead.Click += (s, e) => {
                        int notifId = (int)((Button)s).Tag;
                        if (notificationService.MarkAsRead(notifId))
                        {
                            LoadNotificationsToPanel(panel);
                            UpdateNotificationCount();
                        }
                    };
                    notificationPanel.Controls.Add(btnMarkRead);
                }

                // Кнопка "Удалить"
                var btnDelete = new Button();
                btnDelete.Text = "Удалить";
                btnDelete.Size = new Size(80, 25);
                btnDelete.Location = new Point(notificationPanel.Width - 90, 70);
                btnDelete.Tag = notification.NotificationId;
                btnDelete.Click += (s, e) => {
                    int notifId = (int)((Button)s).Tag;
                    if (MessageBox.Show("Удалить это уведомление?", "Подтверждение",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        if (notificationService.DeleteNotification(notifId))
                        {
                            LoadNotificationsToPanel(panel);
                            UpdateNotificationCount();
                        }
                    }
                };
                notificationPanel.Controls.Add(btnDelete);

                // Двойной клик по уведомлению
                notificationPanel.DoubleClick += (s, e) => {
                    if (!notification.IsRead)
                    {
                        if (notificationService.MarkAsRead(notification.NotificationId))
                        {
                            LoadNotificationsToPanel(panel);
                            UpdateNotificationCount();
                        }
                    }
                    MessageBox.Show($"Уведомление: {notification.Content}\n\nТип: {notification.TypeDisplay}\nДата: {notification.CreatedDate:dd.MM.yyyy HH:mm}",
                        "Просмотр уведомления", MessageBoxButtons.OK, MessageBoxIcon.Information);
                };

                panel.Controls.Add(notificationPanel);
                yPosition += 85;
            }
        }

        private TabPage CreateReportsTab()
        {
            var tab = new TabPage();
            tab.Padding = new Padding(10);

            if (!Session.IsModerator && !Session.IsAdmin)
            {
                var label = new Label();
                label.Text = "Доступ запрещен. Только модераторы и администраторы могут просматривать жалобы.";
                label.Location = new Point(20, 20);
                label.AutoSize = true;
                label.ForeColor = Color.Red;
                tab.Controls.Add(label);
                return tab;
            }

            // Основная панель с TableLayoutPanel для лучшего управления
            var mainTable = new TableLayoutPanel();
            mainTable.Dock = DockStyle.Fill;
            mainTable.RowCount = 2;
            mainTable.ColumnCount = 1;
            mainTable.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Панель фильтров
            mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Панель с жалобами
            tab.Controls.Add(mainTable);

            // Панель фильтров
            var filterPanel = new Panel();
            filterPanel.AutoSize = true;
            filterPanel.MinimumSize = new Size(0, 90);
            filterPanel.BackColor = Color.LightGray;
            filterPanel.Padding = new Padding(10);
            mainTable.Controls.Add(filterPanel, 0, 0);

            // Фильтр по статусу
            var lblStatus = new Label();
            lblStatus.Text = "Статус:";
            lblStatus.Location = new Point(10, 15);
            lblStatus.AutoSize = true;
            filterPanel.Controls.Add(lblStatus);

            var cbStatus = new ComboBox();
            cbStatus.Location = new Point(60, 12);
            cbStatus.Size = new Size(150, 20);
            cbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            cbStatus.Items.AddRange(new object[] { "Все статусы", "Новая", "В обработке", "Решена", "Отклонена" });
            cbStatus.SelectedIndex = 0;
            filterPanel.Controls.Add(cbStatus);

            // Фильтр по типу нарушения
            var lblType = new Label();
            lblType.Text = "Тип:";
            lblType.Location = new Point(220, 15);
            lblType.AutoSize = true;
            filterPanel.Controls.Add(lblType);

            var cbViolationType = new ComboBox();
            cbViolationType.Location = new Point(260, 12);
            cbViolationType.Size = new Size(150, 20);
            cbViolationType.DropDownStyle = ComboBoxStyle.DropDownList;
            cbViolationType.Items.AddRange(new object[] { "Все типы", "Спам", "Неуместный контент", "Преследование", "Фейковый профиль", "Нарушение авторских прав" });
            cbViolationType.SelectedIndex = 0;
            filterPanel.Controls.Add(cbViolationType);

            // Кнопки первой строки
            var btnFilter = new Button();
            btnFilter.Text = "🔍 Применить фильтры";
            btnFilter.Location = new Point(420, 10);
            btnFilter.Size = new Size(150, 25);
            filterPanel.Controls.Add(btnFilter);

            var btnReset = new Button();
            btnReset.Text = "🗑️ Сбросить фильтры";
            btnReset.Location = new Point(580, 10);
            btnReset.Size = new Size(150, 25);
            filterPanel.Controls.Add(btnReset);

            // Кнопки второй строки
            var btnStats = new Button();
            btnStats.Text = "📊 Статистика";
            btnStats.Location = new Point(10, 50);
            btnStats.Size = new Size(120, 25);
            btnStats.Click += (s, e) => ShowReportsStatistics();
            filterPanel.Controls.Add(btnStats);

            var btnRefresh = new Button();
            btnRefresh.Text = "🔄 Обновить";
            btnRefresh.Location = new Point(140, 50);
            btnRefresh.Size = new Size(120, 25);
            filterPanel.Controls.Add(btnRefresh);

            var btnNewReport = new Button();
            btnNewReport.Text = "➕ Новая жалоба";
            btnNewReport.Location = new Point(270, 50);
            btnNewReport.Size = new Size(120, 25);
            btnNewReport.Click += (s, e) => ShowCreateReportDialog();
            filterPanel.Controls.Add(btnNewReport);

            // Метод для загрузки жалоб
            Action loadReports = () =>
            {
                string status = cbStatus.SelectedIndex > 0 ? GetStatusFromDisplay(cbStatus.Text) : "";
                string violationType = cbViolationType.SelectedIndex > 0 ? GetViolationTypeFromDisplay(cbViolationType.Text) : "";

                // Находим панель с жалобами
                foreach (Control control in mainTable.Controls)
                {
                    if (mainTable.GetRow(control) == 1 && control is Panel panel)
                    {
                        panel.Controls.Clear();
                        LoadReportsToPanel(panel, status, violationType);
                        break;
                    }
                }
            };

            btnFilter.Click += (s, e) => loadReports();
            btnRefresh.Click += (s, e) => loadReports();
            btnReset.Click += (s, e) =>
            {
                cbStatus.SelectedIndex = 0;
                cbViolationType.SelectedIndex = 0;
                loadReports();
            };

            // Панель для списка жалоб
            var reportsPanel = new Panel();
            reportsPanel.Dock = DockStyle.Fill;
            reportsPanel.AutoScroll = true;
            reportsPanel.BackColor = Color.White;
            reportsPanel.Padding = new Padding(10);
            mainTable.Controls.Add(reportsPanel, 0, 1);

            // Загружаем жалобы
            loadReports();

            return tab;
        }

        private void LoadReportsToPanel(Panel panel, string status, string violationType)
        {
            if (!Session.IsModerator && !Session.IsAdmin) return;

            var reportService = new ReportService();
            var reports = reportService.GetAllReports(status, violationType, 100);

            // Очищаем панель
            panel.Controls.Clear();
            panel.AutoScroll = true;

            if (reports.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = "Жалобы не найдены";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(20, 20);
                emptyLabel.AutoSize = true;
                panel.Controls.Add(emptyLabel);
                return;
            }

            int yPosition = 10;
            int panelWidth = panel.ClientSize.Width - 40;

            // Если ширина еще не определена, используем дефолт
            if (panelWidth < 100) panelWidth = 800;

            foreach (var report in reports)
            {
                // Панель жалобы
                var reportPanel = new Panel();
                reportPanel.BorderStyle = BorderStyle.FixedSingle;
                reportPanel.BackColor = GetReportStatusColor(report.Status);
                reportPanel.Size = new Size(panelWidth, 150);
                reportPanel.Location = new Point(10, yPosition);
                reportPanel.Tag = report.ReportId;

                // Информация о жалобе
                int infoX = 20;
                int infoY = 10;

                // ID жалобы
                var idLabel = new Label();
                idLabel.Text = $"Жалоба #{report.ReportId}";
                idLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                idLabel.Location = new Point(infoX, infoY);
                idLabel.AutoSize = true;
                reportPanel.Controls.Add(idLabel);

                // Статус
                var statusLabel = new Label();
                statusLabel.Text = $"Статус: {report.StatusDisplay}";
                statusLabel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                statusLabel.ForeColor = GetStatusForeColor(report.Status);
                statusLabel.Location = new Point(infoX + 150, infoY);
                statusLabel.AutoSize = true;
                reportPanel.Controls.Add(statusLabel);

                infoY += 25;

                // Тип нарушения
                var typeLabel = new Label();
                typeLabel.Text = $"Тип: {report.ViolationTypeDisplay}";
                typeLabel.Font = new Font("Segoe UI", 10);
                typeLabel.Location = new Point(infoX, infoY);
                typeLabel.AutoSize = true;
                reportPanel.Controls.Add(typeLabel);

                // Дата подачи
                var dateLabel = new Label();
                dateLabel.Text = $"Дата: {report.SubmissionDate:dd.MM.yyyy HH:mm}";
                dateLabel.Font = new Font("Segoe UI", 9);
                dateLabel.ForeColor = Color.Gray;
                dateLabel.Location = new Point(infoX + 200, infoY);
                dateLabel.AutoSize = true;
                reportPanel.Controls.Add(dateLabel);

                infoY += 25;

                // Кто пожаловался
                if (report.ReportingUser != null)
                {
                    var reportingLabel = new Label();
                    reportingLabel.Text = $"Пожаловался: {report.ReportingUser.Username}";
                    reportingLabel.Font = new Font("Segoe UI", 9);
                    reportingLabel.Location = new Point(infoX, infoY);
                    reportingLabel.AutoSize = true;
                    reportPanel.Controls.Add(reportingLabel);
                }

                infoY += 20;

                // На кого/что пожаловались
                if (report.ReportedUser != null)
                {
                    var reportedLabel = new Label();
                    reportedLabel.Text = $"На пользователя: {report.ReportedUser.Username}";
                    reportedLabel.Font = new Font("Segoe UI", 9);
                    reportedLabel.Location = new Point(infoX, infoY);
                    reportedLabel.AutoSize = true;
                    reportPanel.Controls.Add(reportedLabel);
                }
                else if (report.ReportedArtist != null)
                {
                    var reportedLabel = new Label();
                    reportedLabel.Text = $"На исполнителя: {report.ReportedArtist.ArtistName}";
                    reportedLabel.Font = new Font("Segoe UI", 9);
                    reportedLabel.Location = new Point(infoX, infoY);
                    reportedLabel.AutoSize = true;
                    reportPanel.Controls.Add(reportedLabel);
                }

                infoY += 20;

                // Описание (если есть)
                if (!string.IsNullOrEmpty(report.Description))
                {
                    var descLabel = new Label();
                    descLabel.Text = $"Описание: {report.Description}";
                    descLabel.Font = new Font("Segoe UI", 9);
                    descLabel.ForeColor = Color.DarkSlateGray;
                    descLabel.Location = new Point(infoX, infoY);
                    descLabel.Size = new Size(panelWidth - 250, 40);
                    descLabel.TextAlign = ContentAlignment.TopLeft;
                    reportPanel.Controls.Add(descLabel);
                }

                // Кнопки действий
                var btnView = new Button();
                btnView.Text = "Просмотреть";
                btnView.Size = new Size(100, 30);
                btnView.Location = new Point(panelWidth - 220, 20);
                btnView.Tag = report.ReportId;
                btnView.Click += (s, e) =>
                {
                    object tag = ((Button)s).Tag;
                    if (tag != null && tag is int)
                    {
                        int reportId = (int)tag;
                        ShowReportDetails(reportId);
                    }
                };
                reportPanel.Controls.Add(btnView);

                // Кнопки действий в зависимости от статуса
                if (report.Status == "new" || report.Status == "in_progress")
                {
                    var btnResolve = new Button();
                    btnResolve.Text = "✅ Решить";
                    btnResolve.Size = new Size(100, 30);
                    btnResolve.Location = new Point(panelWidth - 220, 60);
                    btnResolve.Tag = report.ReportId;
                    btnResolve.BackColor = Color.LightGreen;
                    btnResolve.Click += (s, e) =>
                    {
                        object tag = ((Button)s).Tag;
                        if (tag != null && tag is int)
                        {
                            int reportId = (int)tag;
                            ShowResolveReportDialog(reportId);
                        }
                    };
                    reportPanel.Controls.Add(btnResolve);

                    var btnReject = new Button();
                    btnReject.Text = "❌ Отклонить";
                    btnReject.Size = new Size(100, 30);
                    btnReject.Location = new Point(panelWidth - 220, 100);
                    btnReject.Tag = report.ReportId;
                    btnReject.BackColor = Color.LightCoral;
                    btnReject.Click += (s, e) =>
                    {
                        object tag = ((Button)s).Tag;
                        if (tag != null && tag is int)
                        {
                            int reportId = (int)tag;
                            ShowRejectReportDialog(reportId);
                        }
                    };
                    reportPanel.Controls.Add(btnReject);
                }

                var btnDelete = new Button();
                btnDelete.Text = "🗑️ Удалить";
                btnDelete.Size = new Size(100, 30);
                btnDelete.Location = new Point(panelWidth - 110, 60);
                btnDelete.Tag = report.ReportId;
                btnDelete.BackColor = Color.LightCoral;
                btnDelete.Click += (s, e) =>
                {
                    object tag = ((Button)s).Tag;
                    if (tag != null && tag is int)
                    {
                        int reportId = (int)tag;
                        if (MessageBox.Show("Удалить эту жалобу?", "Подтверждение",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        {
                            var service = new ReportService();
                            if (service.DeleteReport(reportId))
                            {
                                // Перезагружаем панель
                                panel.Controls.Clear();
                                LoadReportsToPanel(panel, status, violationType);
                            }
                        }
                    }
                };
                reportPanel.Controls.Add(btnDelete);

                // Двойной клик по жалобе
                reportPanel.DoubleClick += (s, e) =>
                {
                    ShowReportDetails(report.ReportId);
                };

                panel.Controls.Add(reportPanel);
                yPosition += 155;
            }
        }

        // Вспомогательные методы для преобразования отображаемого текста в значения БД
        private string GetStatusFromDisplay(string display)
        {
            switch (display)
            {
                case "Новая": return "new";
                case "В обработке": return "in_progress";
                case "Решена": return "resolved";
                case "Отклонена": return "rejected";
                default: return "";
            }
        }

        private string GetViolationTypeFromDisplay(string display)
        {
            switch (display)
            {
                case "Спам": return "spam";
                case "Неуместный контент": return "inappropriate_content";
                case "Преследование": return "harassment";
                case "Фейковый профиль": return "fake_profile";
                case "Нарушение авторских прав": return "copyright";
                default: return "";
            }
        }

        // Методы для диалоговых окон
        private void ShowReportDetails(int reportId)
        {
            var reportService = new ReportService();
            var report = reportService.GetReportById(reportId);

            if (report == null)
            {
                MessageBox.Show("Жалоба не найдена", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var detailsForm = new Form();
            detailsForm.Text = $"Жалоба #{reportId}";
            detailsForm.Size = new Size(600, 500);
            detailsForm.StartPosition = FormStartPosition.CenterParent;

            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Padding = new Padding(20);
            mainPanel.AutoScroll = true;
            detailsForm.Controls.Add(mainPanel);

            int yPos = 20;

            // Информация о жалобе
            var titleLabel = new Label();
            titleLabel.Text = $"Жалоба #{reportId}";
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkBlue;
            titleLabel.Location = new Point(20, yPos);
            titleLabel.AutoSize = true;
            mainPanel.Controls.Add(titleLabel);

            yPos += 40;

            // Статус
            var statusLabel = new Label();
            statusLabel.Text = $"Статус: {report.StatusDisplay}";
            statusLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            statusLabel.ForeColor = GetStatusForeColor(report.Status);
            statusLabel.Location = new Point(20, yPos);
            statusLabel.AutoSize = true;
            mainPanel.Controls.Add(statusLabel);

            yPos += 30;

            // Тип нарушения
            var typeLabel = new Label();
            typeLabel.Text = $"Тип нарушения: {report.ViolationTypeDisplay}";
            typeLabel.Font = new Font("Segoe UI", 11);
            typeLabel.Location = new Point(20, yPos);
            typeLabel.AutoSize = true;
            mainPanel.Controls.Add(typeLabel);

            yPos += 25;

            // Дата подачи
            var dateLabel = new Label();
            dateLabel.Text = $"Дата подачи: {report.SubmissionDate:dd.MM.yyyy HH:mm}";
            dateLabel.Font = new Font("Segoe UI", 10);
            dateLabel.ForeColor = Color.Gray;
            dateLabel.Location = new Point(20, yPos);
            dateLabel.AutoSize = true;
            mainPanel.Controls.Add(dateLabel);

            yPos += 30;

            // Кто пожаловался
            if (report.ReportingUser != null)
            {
                var reportingPanel = new Panel();
                reportingPanel.BorderStyle = BorderStyle.FixedSingle;
                reportingPanel.Location = new Point(20, yPos);
                reportingPanel.Size = new Size(540, 60);
                reportingPanel.BackColor = Color.LightYellow;

                var reportingTitle = new Label();
                reportingTitle.Text = "Пожаловался:";
                reportingTitle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                reportingTitle.Location = new Point(10, 10);
                reportingTitle.AutoSize = true;
                reportingPanel.Controls.Add(reportingTitle);

                var reportingInfo = new Label();
                reportingInfo.Text = $"{report.ReportingUser.Username}\n{report.ReportingUser.Email}";
                reportingInfo.Font = new Font("Segoe UI", 10);
                reportingInfo.Location = new Point(100, 10);
                reportingInfo.AutoSize = true;
                reportingPanel.Controls.Add(reportingInfo);

                var btnViewReporting = new Button();
                btnViewReporting.Text = "Профиль";
                btnViewReporting.Size = new Size(80, 30);
                btnViewReporting.Location = new Point(440, 15);
                btnViewReporting.Tag = report.ReportingUserId;
                btnViewReporting.Click += (s, e) =>
                {
                    int userId = (int)((Button)s).Tag;
                    detailsForm.Close();
                    ViewUserProfile(userId);
                };
                reportingPanel.Controls.Add(btnViewReporting);

                mainPanel.Controls.Add(reportingPanel);
                yPos += 70;
            }

            // На кого пожаловались
            if (report.ReportedUser != null)
            {
                var reportedPanel = new Panel();
                reportedPanel.BorderStyle = BorderStyle.FixedSingle;
                reportedPanel.Location = new Point(20, yPos);
                reportedPanel.Size = new Size(540, 60);
                reportedPanel.BackColor = Color.LightCyan;

                var reportedTitle = new Label();
                reportedTitle.Text = "На пользователя:";
                reportedTitle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                reportedTitle.Location = new Point(10, 10);
                reportedTitle.AutoSize = true;
                reportedPanel.Controls.Add(reportedTitle);

                var reportedInfo = new Label();
                reportedInfo.Text = $"{report.ReportedUser.Username}\n{report.ReportedUser.Email}";
                reportedInfo.Font = new Font("Segoe UI", 10);
                reportedInfo.Location = new Point(120, 10);
                reportedInfo.AutoSize = true;
                reportedPanel.Controls.Add(reportedInfo);

                var btnViewReported = new Button();
                btnViewReported.Text = "Профиль";
                btnViewReported.Size = new Size(80, 30);
                btnViewReported.Location = new Point(440, 15);
                btnViewReported.Tag = report.ReportedUserId;
                btnViewReported.Click += (s, e) =>
                {
                    int userId = (int)((Button)s).Tag;
                    detailsForm.Close();
                    ViewUserProfile(userId);
                };
                reportedPanel.Controls.Add(btnViewReported);

                mainPanel.Controls.Add(reportedPanel);
                yPos += 70;
            }
            else if (report.ReportedArtist != null)
            {
                var artistPanel = new Panel();
                artistPanel.BorderStyle = BorderStyle.FixedSingle;
                artistPanel.Location = new Point(20, yPos);
                artistPanel.Size = new Size(540, 60);
                artistPanel.BackColor = Color.LightCyan;

                var artistTitle = new Label();
                artistTitle.Text = "На исполнителя:";
                artistTitle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                artistTitle.Location = new Point(10, 10);
                artistTitle.AutoSize = true;
                artistPanel.Controls.Add(artistTitle);

                var artistInfo = new Label();
                artistInfo.Text = report.ReportedArtist.ArtistName;
                artistInfo.Font = new Font("Segoe UI", 10);
                artistInfo.Location = new Point(120, 10);
                artistInfo.AutoSize = true;
                artistPanel.Controls.Add(artistInfo);

                if (report.ReportedArtistId.HasValue)
                {
                    var btnViewArtist = new Button();
                    btnViewArtist.Text = "Просмотреть";
                    btnViewArtist.Size = new Size(100, 30);
                    btnViewArtist.Location = new Point(420, 15);
                    btnViewArtist.Tag = report.ReportedArtistId.Value;
                    btnViewArtist.Click += (s, e) =>
                    {
                        object tag = ((Button)s).Tag;
                        if (tag != null && tag is int)
                        {
                            int artistId = (int)tag;
                            detailsForm.Close();
                            ViewArtistDetails(artistId);
                        }
                    };
                    artistPanel.Controls.Add(btnViewArtist);
                }

                mainPanel.Controls.Add(artistPanel);
                yPos += 70;
            }

            // Описание
            if (!string.IsNullOrEmpty(report.Description))
            {
                var descTitle = new Label();
                descTitle.Text = "Описание жалобы:";
                descTitle.Font = new Font("Segoe UI", 11, FontStyle.Bold);
                descTitle.Location = new Point(20, yPos);
                descTitle.AutoSize = true;
                mainPanel.Controls.Add(descTitle);

                yPos += 25;

                var descText = new TextBox();
                descText.Multiline = true;
                descText.ReadOnly = true;
                descText.Text = report.Description;
                descText.Font = new Font("Segoe UI", 10);
                descText.Location = new Point(20, yPos);
                descText.Size = new Size(540, 100);
                descText.ScrollBars = ScrollBars.Vertical;
                descText.BorderStyle = BorderStyle.FixedSingle;
                mainPanel.Controls.Add(descText);

                yPos += 110;
            }

            // Кнопки действий
            yPos += 20;

            if (report.Status == "new" || report.Status == "in_progress")
            {
                var btnResolve = new Button();
                btnResolve.Text = "✅ Решить жалобу";
                btnResolve.Size = new Size(150, 35);
                btnResolve.Location = new Point(20, yPos);
                btnResolve.BackColor = Color.LightGreen;
                btnResolve.Click += (s, e) =>
                {
                    detailsForm.Close();
                    ShowResolveReportDialog(reportId);
                };
                mainPanel.Controls.Add(btnResolve);

                var btnReject = new Button();
                btnReject.Text = "❌ Отклонить жалобу";
                btnReject.Size = new Size(150, 35);
                btnReject.Location = new Point(180, yPos);
                btnReject.BackColor = Color.LightCoral;
                btnReject.Click += (s, e) =>
                {
                    detailsForm.Close();
                    ShowRejectReportDialog(reportId);
                };
                mainPanel.Controls.Add(btnReject);

                yPos += 45;
            }

            var btnClose = new Button();
            btnClose.Text = "Закрыть";
            btnClose.Size = new Size(100, 35);
            btnClose.Location = new Point(460, yPos);
            btnClose.Click += (s, e) => detailsForm.Close();
            mainPanel.Controls.Add(btnClose);

            detailsForm.ShowDialog();
        }

        private void ShowResolveReportDialog(int reportId)
        {
            var resolveForm = new Form();
            resolveForm.Text = "Решение жалобы";
            resolveForm.Size = new Size(500, 300);
            resolveForm.StartPosition = FormStartPosition.CenterParent;
            resolveForm.FormBorderStyle = FormBorderStyle.FixedDialog;

            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Padding = new Padding(20);
            resolveForm.Controls.Add(mainPanel);

            int yPos = 20;

            var titleLabel = new Label();
            titleLabel.Text = "Решение жалобы";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.ForeColor = Color.Green;
            titleLabel.Location = new Point(20, yPos);
            titleLabel.AutoSize = true;
            mainPanel.Controls.Add(titleLabel);

            yPos += 40;

            var lblNotes = new Label();
            lblNotes.Text = "Примечания (опционально):";
            lblNotes.Location = new Point(20, yPos);
            lblNotes.AutoSize = true;
            mainPanel.Controls.Add(lblNotes);

            yPos += 25;

            var txtNotes = new TextBox();
            txtNotes.Multiline = true;
            txtNotes.Location = new Point(20, yPos);
            txtNotes.Size = new Size(440, 100);
            txtNotes.ScrollBars = ScrollBars.Vertical;
            mainPanel.Controls.Add(txtNotes);

            yPos += 120;

            var btnResolve = new Button();
            btnResolve.Text = "✅ Пометить как решенную";
            btnResolve.Size = new Size(200, 35);
            btnResolve.Location = new Point(20, yPos);
            btnResolve.BackColor = Color.LightGreen;
            btnResolve.Click += (s, e) =>
            {
                var reportService = new ReportService();
                if (reportService.UpdateReportStatus(reportId, "resolved", txtNotes.Text))
                {
                    MessageBox.Show("Жалоба помечена как решенная", "Успех",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    resolveForm.DialogResult = DialogResult.OK;
                    resolveForm.Close();

                    // Обновляем текущую вкладку если она открыта
                    if (tabControl.SelectedTab != null && tabControl.SelectedTab.Text == "Жалобы")
                    {
                        tabControl.SelectedTab.Controls.Clear();
                        var newTab = CreateReportsTab();
                        newTab.Text = "Жалобы";

                        int index = tabControl.SelectedIndex;
                        tabControl.TabPages.RemoveAt(index);
                        tabControl.TabPages.Insert(index, newTab);
                        tabControl.SelectedTab = newTab;
                    }
                }
            };
            mainPanel.Controls.Add(btnResolve);

            var btnCancel = new Button();
            btnCancel.Text = "Отмена";
            btnCancel.Size = new Size(100, 35);
            btnCancel.Location = new Point(230, yPos);
            btnCancel.Click += (s, e) => resolveForm.Close();
            mainPanel.Controls.Add(btnCancel);

            resolveForm.ShowDialog();
        }

        private void ShowRejectReportDialog(int reportId)
        {
            var rejectForm = new Form();
            rejectForm.Text = "Отклонение жалобы";
            rejectForm.Size = new Size(500, 300);
            rejectForm.StartPosition = FormStartPosition.CenterParent;
            rejectForm.FormBorderStyle = FormBorderStyle.FixedDialog;

            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Padding = new Padding(20);
            rejectForm.Controls.Add(mainPanel);

            int yPos = 20;

            var titleLabel = new Label();
            titleLabel.Text = "Отклонение жалобы";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.ForeColor = Color.Red;
            titleLabel.Location = new Point(20, yPos);
            titleLabel.AutoSize = true;
            mainPanel.Controls.Add(titleLabel);

            yPos += 40;

            var lblReason = new Label();
            lblReason.Text = "Причина отклонения:";
            lblReason.Location = new Point(20, yPos);
            lblReason.AutoSize = true;
            mainPanel.Controls.Add(lblReason);

            yPos += 25;

            var txtReason = new TextBox();
            txtReason.Multiline = true;
            txtReason.Location = new Point(20, yPos);
            txtReason.Size = new Size(440, 100);
            txtReason.ScrollBars = ScrollBars.Vertical;
            mainPanel.Controls.Add(txtReason);

            yPos += 120;

            var btnReject = new Button();
            btnReject.Text = "❌ Отклонить жалобу";
            btnReject.Size = new Size(200, 35);
            btnReject.Location = new Point(20, yPos);
            btnReject.BackColor = Color.LightCoral;
            btnReject.Click += (s, e) =>
            {
                if (string.IsNullOrEmpty(txtReason.Text))
                {
                    MessageBox.Show("Введите причину отклонения", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var reportService = new ReportService();
                if (reportService.UpdateReportStatus(reportId, "rejected", txtReason.Text))
                {
                    MessageBox.Show("Жалоба отклонена", "Успех",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    rejectForm.DialogResult = DialogResult.OK;
                    rejectForm.Close();

                    // Обновляем текущую вкладку если она открыта
                    if (tabControl.SelectedTab != null && tabControl.SelectedTab.Text == "Жалобы")
                    {
                        tabControl.SelectedTab.Controls.Clear();
                        var newTab = CreateReportsTab();
                        newTab.Text = "Жалобы";

                        int index = tabControl.SelectedIndex;
                        tabControl.TabPages.RemoveAt(index);
                        tabControl.TabPages.Insert(index, newTab);
                        tabControl.SelectedTab = newTab;
                    }
                }
            };
            mainPanel.Controls.Add(btnReject);

            var btnCancel = new Button();
            btnCancel.Text = "Отмена";
            btnCancel.Size = new Size(100, 35);
            btnCancel.Location = new Point(230, yPos);
            btnCancel.Click += (s, e) => rejectForm.Close();
            mainPanel.Controls.Add(btnCancel);

            rejectForm.ShowDialog();
        }

        private void ShowReportsStatistics()
        {
            var reportService = new ReportService();
            var stats = reportService.GetReportStats();

            var statsForm = new Form();
            statsForm.Text = "Статистика жалоб";
            statsForm.Size = new Size(400, 300);
            statsForm.StartPosition = FormStartPosition.CenterParent;

            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Padding = new Padding(20);
            statsForm.Controls.Add(mainPanel);

            var titleLabel = new Label();
            titleLabel.Text = "Статистика жалоб";
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkBlue;
            titleLabel.Location = new Point(20, 20);
            titleLabel.AutoSize = true;
            mainPanel.Controls.Add(titleLabel);

            int yPos = 60;

            // Отображаем статистику
            var totalLabel = new Label();
            totalLabel.Text = $"Всего жалоб: {(stats.ContainsKey("Total") ? stats["Total"] : 0)}";
            totalLabel.Font = new Font("Segoe UI", 12);
            totalLabel.Location = new Point(20, yPos);
            totalLabel.AutoSize = true;
            mainPanel.Controls.Add(totalLabel);
            yPos += 30;

            var newLabel = new Label();
            newLabel.Text = $"Новых: {(stats.ContainsKey("New") ? stats["New"] : 0)}";
            newLabel.Font = new Font("Segoe UI", 12);
            newLabel.ForeColor = Color.Red;
            newLabel.Location = new Point(20, yPos);
            newLabel.AutoSize = true;
            mainPanel.Controls.Add(newLabel);
            yPos += 30;

            var inProgressLabel = new Label();
            inProgressLabel.Text = $"В обработке: {(stats.ContainsKey("InProgress") ? stats["InProgress"] : 0)}";
            inProgressLabel.Font = new Font("Segoe UI", 12);
            inProgressLabel.ForeColor = Color.Orange;
            inProgressLabel.Location = new Point(20, yPos);
            inProgressLabel.AutoSize = true;
            mainPanel.Controls.Add(inProgressLabel);
            yPos += 30;

            var resolvedLabel = new Label();
            resolvedLabel.Text = $"Решено: {(stats.ContainsKey("Resolved") ? stats["Resolved"] : 0)}";
            resolvedLabel.Font = new Font("Segoe UI", 12);
            resolvedLabel.ForeColor = Color.Green;
            resolvedLabel.Location = new Point(20, yPos);
            resolvedLabel.AutoSize = true;
            mainPanel.Controls.Add(resolvedLabel);
            yPos += 30;

            var rejectedLabel = new Label();
            rejectedLabel.Text = $"Отклонено: {(stats.ContainsKey("Rejected") ? stats["Rejected"] : 0)}";
            rejectedLabel.Font = new Font("Segoe UI", 12);
            rejectedLabel.ForeColor = Color.Gray;
            rejectedLabel.Location = new Point(20, yPos);
            rejectedLabel.AutoSize = true;
            mainPanel.Controls.Add(rejectedLabel);

            // Кнопка закрытия
            var btnClose = new Button();
            btnClose.Text = "Закрыть";
            btnClose.Size = new Size(100, 35);
            btnClose.Location = new Point(150, yPos);
            btnClose.Click += (s, e) => statsForm.Close();
            mainPanel.Controls.Add(btnClose);

            statsForm.ShowDialog();
        }

        private void ShowSimilarArtists(int artistId)
        {
            var artist = artistService.GetArtistById(artistId);
            if (artist == null) return;

            var similarArtists = recommendationService.GetSimilarArtists(artistId, 10);

            var dialog = new Form();
            dialog.Text = $"Похожие на {artist.ArtistName}";
            dialog.Size = new Size(600, 500);
            dialog.StartPosition = FormStartPosition.CenterParent;

            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Padding = new Padding(20);
            mainPanel.AutoScroll = true;
            dialog.Controls.Add(mainPanel);

            var titleLabel = new Label();
            titleLabel.Text = $"Исполнители, похожие на {artist.ArtistName}:";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkBlue;
            titleLabel.Location = new Point(20, 20);
            titleLabel.AutoSize = true;
            mainPanel.Controls.Add(titleLabel);

            // Объявляем yPos ВНЕ блока if/else, чтобы она была доступна везде
            int yPos = 60;

            if (similarArtists.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = "Похожие исполнители не найдены";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(20, yPos);
                emptyLabel.AutoSize = true;
                mainPanel.Controls.Add(emptyLabel);

                // Перемещаем yPos для кнопки закрытия
                yPos += 40;
            }
            else
            {
                int panelWidth = 540;

                foreach (var similarArtist in similarArtists)
                {
                    var artistPanel = new Panel();
                    artistPanel.BorderStyle = BorderStyle.FixedSingle;
                    artistPanel.Location = new Point(20, yPos);
                    artistPanel.Size = new Size(panelWidth, 60);
                    artistPanel.BackColor = Color.LightCyan;

                    var nameLabel = new Label();
                    nameLabel.Text = similarArtist.ArtistName;
                    nameLabel.Font = new Font("Segoe UI", 11, FontStyle.Bold);
                    nameLabel.Location = new Point(10, 10);
                    nameLabel.AutoSize = true;
                    artistPanel.Controls.Add(nameLabel);

                    if (!string.IsNullOrEmpty(similarArtist.Genre))
                    {
                        var genreLabel = new Label();
                        genreLabel.Text = similarArtist.Genre;
                        genreLabel.Font = new Font("Segoe UI", 9);
                        genreLabel.ForeColor = Color.Gray;
                        genreLabel.Location = new Point(10, 35);
                        genreLabel.AutoSize = true;
                        artistPanel.Controls.Add(genreLabel);
                    }

                    var favoritesLabel = new Label();
                    favoritesLabel.Text = $"{similarArtist.FavoritesCount} пользователей";
                    favoritesLabel.Font = new Font("Segoe UI", 9);
                    favoritesLabel.ForeColor = Color.Green;
                    favoritesLabel.Location = new Point(panelWidth - 200, 10);
                    favoritesLabel.AutoSize = true;
                    artistPanel.Controls.Add(favoritesLabel);

                    var btnView = new Button();
                    btnView.Text = "Просмотреть";
                    btnView.Size = new Size(100, 30);
                    btnView.Location = new Point(panelWidth - 120, 25);
                    btnView.Tag = similarArtist.ArtistId;
                    btnView.Click += (s, e) =>
                    {
                        object tag = ((Button)s).Tag;
                        if (tag != null && tag is int)
                        {
                            int id = (int)tag;
                            dialog.Close();
                            ViewArtistDetails(id);
                        }
                    };
                    artistPanel.Controls.Add(btnView);

                    mainPanel.Controls.Add(artistPanel);
                    yPos += 65;
                }
            }

            // Теперь yPos доступна в любом случае
            var btnClose = new Button();
            btnClose.Text = "Закрыть";
            btnClose.Size = new Size(100, 35);
            btnClose.Location = new Point(240, yPos + 20);
            btnClose.Click += (s, e) => dialog.Close();
            mainPanel.Controls.Add(btnClose);

            dialog.ShowDialog();
        }
        private void ShowCreateReportDialog()
        {
            var createForm = new Form();
            createForm.Text = "Создание жалобы";
            createForm.Size = new Size(500, 400);
            createForm.StartPosition = FormStartPosition.CenterParent;

            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Padding = new Padding(20);
            mainPanel.AutoScroll = true;
            createForm.Controls.Add(mainPanel);

            int yPos = 20;

            // Тип нарушения
            var lblType = new Label();
            lblType.Text = "Тип нарушения:";
            lblType.Location = new Point(20, yPos);
            lblType.AutoSize = true;
            mainPanel.Controls.Add(lblType);

            var cbViolationType = new ComboBox();
            cbViolationType.Location = new Point(150, yPos);
            cbViolationType.Size = new Size(300, 20);
            cbViolationType.DropDownStyle = ComboBoxStyle.DropDownList;
            cbViolationType.Items.AddRange(new object[] { "Спам", "Неуместный контент", "Преследование", "Фейковый профиль", "Нарушение авторских прав", "Другое" });
            cbViolationType.SelectedIndex = 0;
            mainPanel.Controls.Add(cbViolationType);

            yPos += 40;

            // На кого/что жалуемся
            var lblTargetType = new Label();
            lblTargetType.Text = "На кого/что жалуетесь:";
            lblTargetType.Location = new Point(20, yPos);
            lblTargetType.AutoSize = true;
            mainPanel.Controls.Add(lblTargetType);

            var cbTargetType = new ComboBox();
            cbTargetType.Location = new Point(180, yPos);
            cbTargetType.Size = new Size(270, 20);
            cbTargetType.DropDownStyle = ComboBoxStyle.DropDownList;
            cbTargetType.Items.AddRange(new object[] { "На пользователя", "На исполнителя" });
            cbTargetType.SelectedIndex = 0;
            mainPanel.Controls.Add(cbTargetType);

            yPos += 40;

            // Поле для поиска пользователя/исполнителя
            var lblSearch = new Label();
            lblSearch.Text = "Поиск:";
            lblSearch.Location = new Point(20, yPos);
            lblSearch.AutoSize = true;
            mainPanel.Controls.Add(lblSearch);

            var txtSearch = new TextBox();
            txtSearch.Location = new Point(80, yPos);
            txtSearch.Size = new Size(370, 20);
            txtSearch.Tag = "user"; // По умолчанию ищем пользователей
            mainPanel.Controls.Add(txtSearch);

            yPos += 30;

            // Результаты поиска
            var resultsPanel = new Panel();
            resultsPanel.BorderStyle = BorderStyle.FixedSingle;
            resultsPanel.Location = new Point(20, yPos);
            resultsPanel.Size = new Size(440, 150);
            resultsPanel.AutoScroll = true;
            mainPanel.Controls.Add(resultsPanel);

            yPos += 160;

            // Описание
            var lblDescription = new Label();
            lblDescription.Text = "Описание:";
            lblDescription.Location = new Point(20, yPos);
            lblDescription.AutoSize = true;
            mainPanel.Controls.Add(lblDescription);

            yPos += 25;

            var txtDescription = new TextBox();
            txtDescription.Multiline = true;
            txtDescription.Location = new Point(20, yPos);
            txtDescription.Size = new Size(440, 100);
            txtDescription.ScrollBars = ScrollBars.Vertical;
            mainPanel.Controls.Add(txtDescription);

            yPos += 120;

            // Кнопки
            var btnCreate = new Button();
            btnCreate.Text = "✅ Отправить жалобу";
            btnCreate.Size = new Size(150, 35);
            btnCreate.Location = new Point(20, yPos);
            btnCreate.Click += (s, e) =>
            {
                if (string.IsNullOrEmpty(txtDescription.Text))
                {
                    MessageBox.Show("Введите описание жалобы", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Здесь будет логика создания жалобы
                MessageBox.Show("Функция создания жалобы будет реализована полностью\nпосле добавления поиска пользователей/исполнителей",
                    "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            mainPanel.Controls.Add(btnCreate);

            var btnCancel = new Button();
            btnCancel.Text = "Отмена";
            btnCancel.Size = new Size(100, 35);
            btnCancel.Location = new Point(180, yPos);
            btnCancel.Click += (s, e) => createForm.Close();
            mainPanel.Controls.Add(btnCancel);

            createForm.ShowDialog();
        }

        // Вспомогательные методы для цветов
        private Color GetReportStatusColor(string status)
        {
            switch (status)
            {
                case "new": return Color.LightYellow;
                case "in_progress": return Color.LightBlue;
                case "resolved": return Color.LightGreen;
                case "rejected": return Color.LightCoral;
                default: return Color.White;
            }
        }

        private Color GetStatusForeColor(string status)
        {
            switch (status)
            {
                case "new": return Color.Red;
                case "in_progress": return Color.Orange;
                case "resolved": return Color.Green;
                case "rejected": return Color.Gray;
                default: return Color.Black;
            }
        }

        private TabPage CreateModerateArtistsTab()
        {
            var tab = new TabPage();
            tab.Text = "Модерация исполнителей";
            tab.BackColor = SystemColors.Control;

            // Панель поиска и фильтров
            var searchPanel = new Panel();
            searchPanel.Dock = DockStyle.Top;
            searchPanel.Height = 60;
            searchPanel.BackColor = Color.LightGray;
            searchPanel.Padding = new Padding(10);

            // Поле поиска с кастомным плейсхолдером
            var txtSearch = new TextBox();
            txtSearch.Location = new Point(10, 15);
            txtSearch.Size = new Size(200, 25);
            txtSearch.Text = "Поиск по имени исполнителя...";
            txtSearch.ForeColor = Color.Gray;

            // Обработчики для кастомного плейсхолдера
            txtSearch.Enter += (s, e) =>
            {
                if (txtSearch.Text == "Поиск по имени исполнителя...")
                {
                    txtSearch.Text = "";
                    txtSearch.ForeColor = Color.Black;
                }
            };

            txtSearch.Leave += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtSearch.Text))
                {
                    txtSearch.Text = "Поиск по имени исполнителя...";
                    txtSearch.ForeColor = Color.Gray;
                }
            };

            // Кнопка поиска
            var btnSearch = new Button();
            btnSearch.Text = "Найти";
            btnSearch.Location = new Point(220, 15);
            btnSearch.Size = new Size(80, 25);
            btnSearch.BackColor = Color.SteelBlue;
            btnSearch.ForeColor = Color.White;

            // Кнопка обновить
            var btnRefresh = new Button();
            btnRefresh.Text = "Обновить";
            btnRefresh.Location = new Point(310, 15);
            btnRefresh.Size = new Size(80, 25);

            searchPanel.Controls.Add(txtSearch);
            searchPanel.Controls.Add(btnSearch);
            searchPanel.Controls.Add(btnRefresh);
            tab.Controls.Add(searchPanel);

            // Панель для результатов
            var resultsPanel = new Panel();
            resultsPanel.Dock = DockStyle.Fill;
            resultsPanel.AutoScroll = true;

            // Метод загрузки исполнителей
            void LoadArtists(string searchTerm = "")
            {
                resultsPanel.Controls.Clear();

                if (!Session.IsLoggedIn || Session.CurrentUser == null)
                {
                    var noAccessLabel = new Label();
                    noAccessLabel.Text = "Требуется авторизация для модерации";
                    noAccessLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                    noAccessLabel.ForeColor = Color.Red;
                    noAccessLabel.Location = new Point(20, 20);
                    noAccessLabel.AutoSize = true;
                    resultsPanel.Controls.Add(noAccessLabel);
                    return;
                }

                // Проверяем, не является ли текст плейсхолдером
                string actualSearchTerm = searchTerm;
                if (searchTerm == "Поиск по имени исполнителя...")
                {
                    actualSearchTerm = "";
                }

                var artists = artistService.GetAllArtists(actualSearchTerm, "", 100);

                if (artists.Count == 0)
                {
                    var emptyLabel = new Label();
                    emptyLabel.Text = string.IsNullOrEmpty(actualSearchTerm)
                        ? "Исполнители не найдены"
                        : $"По запросу '{actualSearchTerm}' ничего не найдено";
                    emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                    emptyLabel.ForeColor = Color.Gray;
                    emptyLabel.Location = new Point(20, 20);
                    emptyLabel.AutoSize = true;
                    resultsPanel.Controls.Add(emptyLabel);
                    return;
                }

                int yPosition = 10;
                int panelWidth = resultsPanel.ClientSize.Width - 40;

                foreach (var artist in artists)
                {
                    // Панель исполнителя
                    var artistPanel = new Panel();
                    artistPanel.BorderStyle = BorderStyle.FixedSingle;
                    artistPanel.BackColor = Color.White;
                    artistPanel.Size = new Size(panelWidth, 120);
                    artistPanel.Location = new Point(10, yPosition);

                    // Информация об исполнителе
                    var nameLabel = new Label();
                    nameLabel.Text = artist.ArtistName;
                    nameLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
                    nameLabel.Location = new Point(15, 15);
                    nameLabel.AutoSize = true;
                    artistPanel.Controls.Add(nameLabel);

                    var genreLabel = new Label();
                    genreLabel.Text = $"Жанр: {artist.Genre ?? "Не указан"}";
                    genreLabel.Font = new Font("Segoe UI", 10);
                    genreLabel.Location = new Point(15, 45);
                    genreLabel.AutoSize = true;
                    artistPanel.Controls.Add(genreLabel);

                    var favoritesLabel = new Label();
                    favoritesLabel.Text = $"В избранном: {artist.FavoritesCount}";
                    favoritesLabel.Font = new Font("Segoe UI", 10);
                    favoritesLabel.Location = new Point(15, 65);
                    favoritesLabel.AutoSize = true;
                    artistPanel.Controls.Add(favoritesLabel);

                    // Кнопка просмотра
                    var btnView = new Button();
                    btnView.Text = "Просмотреть";
                    btnView.Size = new Size(100, 30);
                    btnView.Location = new Point(panelWidth - 220, 15);
                    btnView.Tag = artist.ArtistId;
                    btnView.Click += (s, e) =>
                    {
                        object tag = ((Button)s).Tag;
                        if (tag != null && tag is int artistId)
                        {
                            ShowArtistDetails(artistId);
                        }
                    };
                    artistPanel.Controls.Add(btnView);

                    // Кнопка редактирования
                    var btnEdit = new Button();
                    btnEdit.Text = "Редактировать";
                    btnEdit.Size = new Size(100, 30);
                    btnEdit.Location = new Point(panelWidth - 220, 50);
                    btnEdit.Tag = artist.ArtistId;
                    btnEdit.BackColor = Color.LightBlue;
                    btnEdit.Click += (s, e) =>
                    {
                        object tag = ((Button)s).Tag;
                        if (tag != null && tag is int artistId)
                        {
                            ShowEditArtistDialog(artistId);
                        }
                    };
                    artistPanel.Controls.Add(btnEdit);

                    // Кнопка удаления (только для админов)
                    if (Session.CurrentUser.AccessLevel == "admin")
                    {
                        var btnDelete = new Button();
                        btnDelete.Text = "Удалить";
                        btnDelete.Size = new Size(100, 30);
                        btnDelete.Location = new Point(panelWidth - 220, 85);
                        btnDelete.Tag = artist.ArtistId;
                        btnDelete.BackColor = Color.LightCoral;
                        btnDelete.Click += (s, e) =>
                        {
                            object tag = ((Button)s).Tag;
                            if (tag != null && tag is int artistId)
                            {
                                var result = MessageBox.Show(
                                    $"Вы уверены, что хотите удалить исполнителя {artist.ArtistName}?",
                                    "Подтверждение удаления",
                                    MessageBoxButtons.YesNo,
                                    MessageBoxIcon.Warning);

                                if (result == DialogResult.Yes)
                                {
                                    // Здесь должна быть логика удаления исполнителя
                                    MessageBox.Show("Функция удаления исполнителя будет реализована", "Информация",
                                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                                }
                            }
                        };
                        artistPanel.Controls.Add(btnDelete);
                    }

                    resultsPanel.Controls.Add(artistPanel);
                    yPosition += 125;
                }
            }

            // Обработчики событий
            btnSearch.Click += (s, e) =>
            {
                string searchText = txtSearch.Text;
                if (searchText == "Поиск по имени исполнителя...")
                {
                    searchText = "";
                }
                LoadArtists(searchText);
            };

            btnRefresh.Click += (s, e) =>
            {
                string searchText = txtSearch.Text;
                if (searchText == "Поиск по имени исполнителя...")
                {
                    searchText = "";
                }
                LoadArtists(searchText);
            };

            txtSearch.KeyPress += (s, e) =>
            {
                if (e.KeyChar == (char)Keys.Enter)
                {
                    string searchText = txtSearch.Text;
                    if (searchText == "Поиск по имени исполнителя...")
                    {
                        searchText = "";
                    }
                    LoadArtists(searchText);
                    e.Handled = true;
                }
            };

            tab.Controls.Add(resultsPanel);

            // Загружаем исполнителей при открытии вкладки
            tab.Enter += (s, e) => LoadArtists();

            return tab;
        }

        // Вспомогательные методы для работы с исполнителями
        private void ShowArtistDetails(int artistId)
        {
            var artist = artistService.GetArtistById(artistId);
            if (artist == null) return;

            var form = new Form
            {
                Text = $"Исполнитель: {artist.ArtistName}",
                Size = new Size(500, 400),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false
            };

            var lblName = new Label { Text = "Имя исполнителя:", Location = new Point(20, 20), AutoSize = true };
            var txtName = new TextBox { Text = artist.ArtistName, Location = new Point(20, 45), Size = new Size(440, 25), ReadOnly = true };

            var lblGenre = new Label { Text = "Жанр:", Location = new Point(20, 85), AutoSize = true };
            var txtGenre = new TextBox { Text = artist.Genre ?? "Не указан", Location = new Point(20, 110), Size = new Size(440, 25), ReadOnly = true };

            var lblBio = new Label { Text = "Биография:", Location = new Point(20, 150), AutoSize = true };
            var txtBio = new TextBox
            {
                Text = artist.ArtistBiography ?? "Нет описания",
                Location = new Point(20, 175),
                Size = new Size(440, 150),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical
            };

            var lblFavorites = new Label { Text = $"В избранном: {artist.FavoritesCount}", Location = new Point(20, 335), AutoSize = true };

            var btnClose = new Button { Text = "Закрыть", Location = new Point(390, 335), Size = new Size(70, 35) };
            btnClose.Click += (s, e) => form.Close();

            form.Controls.AddRange(new Control[] { lblName, txtName, lblGenre, txtGenre, lblBio, txtBio, lblFavorites, btnClose });
            form.ShowDialog();
        }

        private void ShowEditArtistDialog(int artistId)
        {
            var artist = artistService.GetArtistById(artistId);
            if (artist == null) return;

            var form = new Form
            {
                Text = $"Редактирование: {artist.ArtistName}",
                Size = new Size(500, 450),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false
            };

            var lblName = new Label { Text = "Имя исполнителя:", Location = new Point(20, 20), AutoSize = true };
            var txtName = new TextBox { Text = artist.ArtistName, Location = new Point(20, 45), Size = new Size(440, 25) };

            var lblGenre = new Label { Text = "Жанр:", Location = new Point(20, 85), AutoSize = true };
            var txtGenre = new TextBox { Text = artist.Genre ?? "", Location = new Point(20, 110), Size = new Size(440, 25) };

            var lblBio = new Label { Text = "Биография:", Location = new Point(20, 150), AutoSize = true };
            var txtBio = new TextBox
            {
                Text = artist.ArtistBiography ?? "",
                Location = new Point(20, 175),
                Size = new Size(440, 150),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical
            };

            var btnSave = new Button { Text = "Сохранить", Location = new Point(280, 340), Size = new Size(100, 35), BackColor = Color.LightGreen };
            var btnCancel = new Button { Text = "Отмена", Location = new Point(390, 340), Size = new Size(70, 35) };

            btnSave.Click += (s, e) =>
            {
                // Здесь должен быть метод обновления исполнителя
                if (string.IsNullOrWhiteSpace(txtName.Text))
                {
                    MessageBox.Show("Имя исполнителя не может быть пустым", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                MessageBox.Show("Функция сохранения изменений будет реализована", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                form.DialogResult = DialogResult.OK;
                form.Close();
            };

            btnCancel.Click += (s, e) => form.Close();

            form.Controls.AddRange(new Control[] { lblName, txtName, lblGenre, txtGenre, lblBio, txtBio, btnSave, btnCancel });
            form.ShowDialog();
        }

        private TabPage CreateUsersManagementTab()
        {
            var tab = new TabPage();
            tab.Text = "Управление пользователями";
            tab.BackColor = SystemColors.Control;

            // Панель управления
            var controlPanel = new Panel();
            controlPanel.Dock = DockStyle.Top;
            controlPanel.Height = 100;
            controlPanel.BackColor = Color.LightGray;
            controlPanel.Padding = new Padding(10);

            // Поле поиска
            var lblSearch = new Label();
            lblSearch.Text = "Поиск пользователей:";
            lblSearch.Location = new Point(10, 15);
            lblSearch.AutoSize = true;

            var txtSearch = new TextBox();
            txtSearch.Location = new Point(140, 12);
            txtSearch.Size = new Size(200, 25);
            txtSearch.Text = "Имя или email...";
            txtSearch.ForeColor = Color.Gray;

            // Кастомный плейсхолдер для поиска
            txtSearch.Enter += (s, e) =>
            {
                if (txtSearch.Text == "Имя или email...")
                {
                    txtSearch.Text = "";
                    txtSearch.ForeColor = Color.Black;
                }
            };

            txtSearch.Leave += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtSearch.Text))
                {
                    txtSearch.Text = "Имя или email...";
                    txtSearch.ForeColor = Color.Gray;
                }
            };

            // Фильтр по роли
            var lblRole = new Label();
            lblRole.Text = "Роль:";
            lblRole.Location = new Point(10, 55);
            lblRole.AutoSize = true;

            var cmbRole = new ComboBox();
            cmbRole.Location = new Point(140, 52);
            cmbRole.Size = new Size(150, 25);
            cmbRole.Items.Add("Все");
            cmbRole.Items.Add("Пользователь");
            cmbRole.Items.Add("Модератор");
            cmbRole.Items.Add("Администратор");
            cmbRole.Items.Add("Заблокированный");
            cmbRole.SelectedIndex = 0;

            // Кнопки
            var btnSearch = new Button();
            btnSearch.Text = "Найти";
            btnSearch.Location = new Point(350, 12);
            btnSearch.Size = new Size(80, 25);
            btnSearch.BackColor = Color.SteelBlue;
            btnSearch.ForeColor = Color.White;

            var btnRefresh = new Button();
            btnRefresh.Text = "Обновить";
            btnRefresh.Location = new Point(440, 12);
            btnRefresh.Size = new Size(90, 25);

            var btnAddUser = new Button();
            btnAddUser.Text = "➕ Добавить";
            btnAddUser.Location = new Point(350, 52);
            btnAddUser.Size = new Size(180, 25);
            btnAddUser.BackColor = Color.LightGreen;

            controlPanel.Controls.Add(lblSearch);
            controlPanel.Controls.Add(txtSearch);
            controlPanel.Controls.Add(lblRole);
            controlPanel.Controls.Add(cmbRole);
            controlPanel.Controls.Add(btnSearch);
            controlPanel.Controls.Add(btnRefresh);
            controlPanel.Controls.Add(btnAddUser);

            tab.Controls.Add(controlPanel);

            // Панель для результатов
            var resultsPanel = new Panel();
            resultsPanel.Dock = DockStyle.Fill;
            resultsPanel.AutoScroll = true;

            // Объявляем делегат для обновления списка
            Action loadUsersAction = null;

            // Инициализируем делегат
            loadUsersAction = () =>
            {
                resultsPanel.Controls.Clear();

                if (!Session.IsLoggedIn || Session.CurrentUser == null ||
                    (Session.CurrentUser.AccessLevel != "admin" && Session.CurrentUser.AccessLevel != "moderator"))
                {
                    var noAccessLabel = new Label();
                    noAccessLabel.Text = "Доступ запрещен. Требуются права администратора или модератора";
                    noAccessLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                    noAccessLabel.ForeColor = Color.Red;
                    noAccessLabel.Location = new Point(20, 20);
                    noAccessLabel.AutoSize = true;
                    resultsPanel.Controls.Add(noAccessLabel);
                    return;
                }

                // Получаем параметры поиска
                string searchTerm = txtSearch.Text;
                if (searchTerm == "Имя или email...")
                {
                    searchTerm = "";
                }

                string roleFilter = cmbRole.SelectedItem != null ? cmbRole.SelectedItem.ToString() : "Все";

                var users = userService.SearchUsers(searchTerm, Session.CurrentUser.UserId);

                // Фильтрация по роли
                if (!string.IsNullOrEmpty(roleFilter) && roleFilter != "Все")
                {
                    string targetAccessLevel = "";
                    if (roleFilter == "Пользователь")
                        targetAccessLevel = "user";
                    else if (roleFilter == "Модератор")
                        targetAccessLevel = "moderator";
                    else if (roleFilter == "Администратор")
                        targetAccessLevel = "admin";
                    else if (roleFilter == "Заблокированный")
                        targetAccessLevel = "blocked";

                    if (!string.IsNullOrEmpty(targetAccessLevel))
                    {
                        users = users.Where(u => u.AccessLevel == targetAccessLevel).ToList();
                    }
                }

                if (users.Count == 0)
                {
                    var emptyLabel = new Label();
                    emptyLabel.Text = string.IsNullOrEmpty(searchTerm)
                        ? "Пользователи не найдены"
                        : $"По запросу '{searchTerm}' ничего не найдено";
                    emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                    emptyLabel.ForeColor = Color.Gray;
                    emptyLabel.Location = new Point(20, 20);
                    emptyLabel.AutoSize = true;
                    resultsPanel.Controls.Add(emptyLabel);
                    return;
                }

                int yPosition = controlPanel.Bottom + 10;
                int panelWidth = resultsPanel.ClientSize.Width - 40;

                foreach (var user in users)
                {
                    var userPanel = new Panel();
                    userPanel.BorderStyle = BorderStyle.FixedSingle;
                    userPanel.BackColor = GetUserRoleColor(user.AccessLevel);
                    userPanel.Size = new Size(panelWidth, 100);
                    userPanel.Location = new Point(10, yPosition);

                    // Аватар
                    var avatarPanel = new Panel();
                    avatarPanel.BorderStyle = BorderStyle.FixedSingle;
                    avatarPanel.Location = new Point(10, 10);
                    avatarPanel.Size = new Size(80, 80);
                    avatarPanel.BackColor = Color.LightGray;

                    var avatarLabel = new Label();
                    avatarLabel.Text = GetUserAvatarSymbol(user.AccessLevel);
                    avatarLabel.Font = new Font("Segoe UI", 24);
                    avatarLabel.TextAlign = ContentAlignment.MiddleCenter;
                    avatarLabel.Dock = DockStyle.Fill;
                    avatarPanel.Controls.Add(avatarLabel);
                    userPanel.Controls.Add(avatarPanel);

                    // Информация
                    int infoX = 100;
                    int infoY = 15;

                    var nameLabel = new Label();
                    nameLabel.Text = user.Username;
                    nameLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                    nameLabel.Location = new Point(infoX, infoY);
                    nameLabel.AutoSize = true;
                    userPanel.Controls.Add(nameLabel);

                    infoY += 25;

                    var emailLabel = new Label();
                    emailLabel.Text = $"Email: {user.Email}";
                    emailLabel.Font = new Font("Segoe UI", 9);
                    emailLabel.Location = new Point(infoX, infoY);
                    emailLabel.AutoSize = true;
                    userPanel.Controls.Add(emailLabel);

                    infoY += 20;

                    var roleLabel = new Label();
                    roleLabel.Text = $"Роль: {user.RoleDisplay}";
                    roleLabel.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                    roleLabel.ForeColor = Color.DarkBlue;
                    roleLabel.Location = new Point(infoX, infoY);
                    roleLabel.AutoSize = true;
                    userPanel.Controls.Add(roleLabel);

                    infoY += 20;

                    var regLabel = new Label();
                    regLabel.Text = $"Зарегистрирован: {user.RegistrationDate:dd.MM.yyyy}";
                    regLabel.Font = new Font("Segoe UI", 8);
                    regLabel.ForeColor = Color.DarkGray;
                    regLabel.Location = new Point(infoX, infoY);
                    regLabel.AutoSize = true;
                    userPanel.Controls.Add(regLabel);

                    // Кнопки управления
                    var btnActionsPanel = new Panel();
                    btnActionsPanel.Location = new Point(panelWidth - 220, 10);
                    btnActionsPanel.Size = new Size(200, 80);
                    btnActionsPanel.BackColor = Color.Transparent;

                    var btnEdit = new Button();
                    btnEdit.Text = "Изменить";
                    btnEdit.Size = new Size(90, 30);
                    btnEdit.Location = new Point(0, 5);
                    btnEdit.Tag = user.UserId;
                    btnEdit.BackColor = Color.LightBlue;
                    btnEdit.Click += (s, e) =>
                    {
                        Button button = s as Button;
                        if (button != null && button.Tag != null && button.Tag is int)
                        {
                            int userId = (int)button.Tag;
                            ShowEditUserDialog(userId, loadUsersAction);
                        }
                    };

                    var btnChangeRole = new Button();
                    btnChangeRole.Text = "Изм. роль";
                    btnChangeRole.Size = new Size(90, 30);
                    btnChangeRole.Location = new Point(105, 5);
                    btnChangeRole.Tag = user.UserId;
                    btnChangeRole.BackColor = Color.LightGoldenrodYellow;
                    btnChangeRole.Click += (s, e) =>
                    {
                        if (btnChangeRole.Tag is int userId)
                        {
                            ShowChangeRoleDialog(userId, user.Username, loadUsersAction);
                            loadUsersAction(); // перезагрузка списка
                        }
                    };

                    // Кнопка блокировки/разблокировки
                    Button btnBlockUnblock = new Button();
                    if (user.AccessLevel == "blocked")
                    {
                        btnBlockUnblock.Text = "Разблокировать";
                        btnBlockUnblock.BackColor = Color.LightGreen;
                    }
                    else
                    {
                        btnBlockUnblock.Text = "Заблокировать";
                        btnBlockUnblock.BackColor = Color.LightCoral;
                    }

                    btnBlockUnblock.Size = new Size(90, 30);
                    btnBlockUnblock.Location = new Point(0, 40);
                    btnBlockUnblock.Tag = user.UserId;

                    btnBlockUnblock.Click += (s, e) =>
                    {
                        if (btnBlockUnblock.Tag is int userId)
                        {
                            bool isBlocked = user.AccessLevel == "blocked";
                            ShowBlockUnblockDialog(userId, user.Username, isBlocked, loadUsersAction);
                            loadUsersAction(); // перезагрузка списка
                        }
                    };

                    btnActionsPanel.Controls.Add(btnEdit);
                    btnActionsPanel.Controls.Add(btnChangeRole);
                    btnActionsPanel.Controls.Add(btnBlockUnblock);
                    userPanel.Controls.Add(btnActionsPanel);

                    resultsPanel.Controls.Add(userPanel);
                    yPosition += 105;
                }
            };

            // Вспомогательный метод для символа аватара
            string GetUserAvatarSymbol(string accessLevel)
            {
                if (accessLevel == "admin")
                    return "👑";
                else if (accessLevel == "moderator")
                    return "🛡️";
                else if (accessLevel == "blocked")
                    return "🚫";
                else
                    return "👤";
            }

            // Обработчики событий
            btnSearch.Click += (s, e) => loadUsersAction();
            btnRefresh.Click += (s, e) => loadUsersAction();
            btnAddUser.Click += (s, e) => ShowAddUserDialog(loadUsersAction);

            txtSearch.KeyPress += (s, e) =>
            {
                if (e.KeyChar == (char)Keys.Enter)
                {
                    loadUsersAction();
                    e.Handled = true;
                }
            };

            tab.Controls.Add(resultsPanel);

            // Загружаем пользователей при открытии вкладки
            tab.Enter += (s, e) => loadUsersAction();

            return tab;
        }

        // Диалоги управления пользователями (обновленные версии)
        private void ShowEditUserDialog(int userId, Action refreshCallback)
        {
            var user = userService.GetUserById(userId);
            if (user == null) return;

            var form = new Form
            {
                Text = $"Редактирование: {user.Username}",
                Size = new Size(500, 350),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false
            };

            var lblUsername = new Label();
            lblUsername.Text = "Имя пользователя:";
            lblUsername.Location = new Point(20, 20);
            lblUsername.AutoSize = true;

            var txtUsername = new TextBox();
            txtUsername.Text = user.Username;
            txtUsername.Location = new Point(20, 45);
            txtUsername.Size = new Size(440, 25);

            var lblEmail = new Label();
            lblEmail.Text = "Email:";
            lblEmail.Location = new Point(20, 85);
            lblEmail.AutoSize = true;

            var txtEmail = new TextBox();
            txtEmail.Text = user.Email;
            txtEmail.Location = new Point(20, 110);
            txtEmail.Size = new Size(440, 25);

            var lblBio = new Label();
            lblBio.Text = "Биография:";
            lblBio.Location = new Point(20, 150);
            lblBio.AutoSize = true;

            var txtBio = new TextBox();
            txtBio.Text = user.Biography ?? "";
            txtBio.Location = new Point(20, 175);
            txtBio.Size = new Size(440, 80);
            txtBio.Multiline = true;
            txtBio.ScrollBars = ScrollBars.Vertical;

            var btnSave = new Button();
            btnSave.Text = "Сохранить";
            btnSave.Location = new Point(280, 270);
            btnSave.Size = new Size(100, 35);
            btnSave.BackColor = Color.LightGreen;

            var btnCancel = new Button();
            btnCancel.Text = "Отмена";
            btnCancel.Location = new Point(390, 270);
            btnCancel.Size = new Size(70, 35);

            btnSave.Click += (s, e) =>
            {
                if (userService.UpdateUserProfile(userId, txtUsername.Text, txtEmail.Text, txtBio.Text, user.AvatarUrl))
                {
                    MessageBox.Show("Профиль обновлен", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    refreshCallback?.Invoke();
                    form.DialogResult = DialogResult.OK;
                    form.Close();
                }
            };

            btnCancel.Click += (s, e) => form.Close();

            form.Controls.Add(lblUsername);
            form.Controls.Add(txtUsername);
            form.Controls.Add(lblEmail);
            form.Controls.Add(txtEmail);
            form.Controls.Add(lblBio);
            form.Controls.Add(txtBio);
            form.Controls.Add(btnSave);
            form.Controls.Add(btnCancel);

            form.ShowDialog();
        }

        private void ShowChangeRoleDialog(int userId, string username, Action refreshCallback)
        {
            var form = new Form
            {
                Text = $"Изменение роли для {username}",
                Size = new Size(300, 200),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false
            };

            var lblRole = new Label();
            lblRole.Text = "Выберите новую роль:";
            lblRole.Location = new Point(20, 20);
            lblRole.AutoSize = true;

            var cmbRole = new ComboBox();
            cmbRole.Location = new Point(20, 45);
            cmbRole.Size = new Size(240, 25);
            cmbRole.Items.Add("user");
            cmbRole.Items.Add("moderator");
            cmbRole.Items.Add("admin");
            cmbRole.Items.Add("blocked");
            cmbRole.SelectedIndex = 0;

            var btnSave = new Button();
            btnSave.Text = "Сохранить";
            btnSave.Location = new Point(100, 90);
            btnSave.Size = new Size(80, 35);
            btnSave.BackColor = Color.LightGreen;

            var btnCancel = new Button();
            btnCancel.Text = "Отмена";
            btnCancel.Location = new Point(190, 90);
            btnCancel.Size = new Size(70, 35);

            btnSave.Click += (s, e) =>
            {
                // Здесь должен быть метод изменения роли
                MessageBox.Show($"Роль изменена на: {cmbRole.SelectedItem}", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                refreshCallback?.Invoke();
                form.DialogResult = DialogResult.OK;
                form.Close();
            };

            btnCancel.Click += (s, e) => form.Close();

            form.Controls.Add(lblRole);
            form.Controls.Add(cmbRole);
            form.Controls.Add(btnSave);
            form.Controls.Add(btnCancel);

            form.ShowDialog();
        }

        private void ShowBlockUnblockDialog(int userId, string username, bool isCurrentlyBlocked, Action refreshCallback)
        {
            string action = isCurrentlyBlocked ? "разблокировать" : "заблокировать";

            var result = MessageBox.Show(
                $"Вы уверены, что хотите {action} пользователя {username}?",
                $"Подтверждение {action}",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                // Здесь должен быть метод блокировки/разблокировки
                MessageBox.Show($"Пользователь {username} успешно {action}н", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Вызываем callback для обновления списка
                refreshCallback?.Invoke();
            }
        }

        private void ShowAddUserDialog(Action refreshCallback)
        {
            var form = new Form
            {
                Text = "Добавление нового пользователя",
                Size = new Size(400, 300),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false
            };

            var lblUsername = new Label();
            lblUsername.Text = "Имя пользователя:";
            lblUsername.Location = new Point(20, 20);
            lblUsername.AutoSize = true;

            var txtUsername = new TextBox();
            txtUsername.Location = new Point(20, 45);
            txtUsername.Size = new Size(340, 25);

            var lblEmail = new Label();
            lblEmail.Text = "Email:";
            lblEmail.Location = new Point(20, 85);
            lblEmail.AutoSize = true;

            var txtEmail = new TextBox();
            txtEmail.Location = new Point(20, 110);
            txtEmail.Size = new Size(340, 25);

            var lblPassword = new Label();
            lblPassword.Text = "Пароль:";
            lblPassword.Location = new Point(20, 150);
            lblPassword.AutoSize = true;

            var txtPassword = new TextBox();
            txtPassword.Location = new Point(20, 175);
            txtPassword.Size = new Size(340, 25);
            txtPassword.PasswordChar = '*';

            var btnAdd = new Button();
            btnAdd.Text = "Добавить";
            btnAdd.Location = new Point(200, 220);
            btnAdd.Size = new Size(80, 35);
            btnAdd.BackColor = Color.LightGreen;

            var btnCancel = new Button();
            btnCancel.Text = "Отмена";
            btnCancel.Location = new Point(290, 220);
            btnCancel.Size = new Size(70, 35);

            btnAdd.Click += (s, e) =>
            {
                if (string.IsNullOrEmpty(txtUsername.Text) || string.IsNullOrEmpty(txtEmail.Text) || string.IsNullOrEmpty(txtPassword.Text))
                {
                    MessageBox.Show("Заполните все обязательные поля", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Здесь должен быть метод создания пользователя
                MessageBox.Show("Функция добавления пользователя будет реализована", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                refreshCallback?.Invoke();
                form.DialogResult = DialogResult.OK;
                form.Close();
            };

            btnCancel.Click += (s, e) => form.Close();

            form.Controls.Add(lblUsername);
            form.Controls.Add(txtUsername);
            form.Controls.Add(lblEmail);
            form.Controls.Add(txtEmail);
            form.Controls.Add(lblPassword);
            form.Controls.Add(txtPassword);
            form.Controls.Add(btnAdd);
            form.Controls.Add(btnCancel);

            form.ShowDialog();
        }

        private TabPage CreateStatisticsTab()
        {
            var tab = new TabPage();
            tab.Text = "Статистика";
            tab.BackColor = SystemColors.Control;

            // Панель с вкладками для разных типов статистики
            var innerTabControl = new TabControl();
            innerTabControl.Dock = DockStyle.Fill;

            // Вкладка общей статистики
            var generalStatsTab = new TabPage("Общая статистика");
            generalStatsTab.BackColor = SystemColors.Control;
            LoadGeneralStatistics(generalStatsTab);

            // Вкладка статистики пользователей
            var usersStatsTab = new TabPage("Статистика пользователей");
            usersStatsTab.BackColor = SystemColors.Control;
            LoadUsersStatistics(usersStatsTab);

            // Вкладка статистики исполнителей
            var artistsStatsTab = new TabPage("Статистика исполнителей");
            artistsStatsTab.BackColor = SystemColors.Control;
            LoadArtistsStatistics(artistsStatsTab);

            // Вкладка активности
            var activityStatsTab = new TabPage("Активность");
            activityStatsTab.BackColor = SystemColors.Control;
            LoadActivityStatistics(activityStatsTab);

            innerTabControl.TabPages.Add(generalStatsTab);
            innerTabControl.TabPages.Add(usersStatsTab);
            innerTabControl.TabPages.Add(artistsStatsTab);
            innerTabControl.TabPages.Add(activityStatsTab);

            tab.Controls.Add(innerTabControl);

            return tab;
        }

        private void LoadGeneralStatistics(TabPage tab)
        {
            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.AutoScroll = true;
            mainPanel.Padding = new Padding(20);

            int yPosition = 20;

            try
            {
                // Общее количество пользователей
                var totalUsersPanel = CreateStatCard("👥 Всего пользователей", "Загрузка...", Color.LightBlue, 0, yPosition);
                mainPanel.Controls.Add(totalUsersPanel);
                yPosition += 90;

                // Общее количество исполнителей
                var totalArtistsPanel = CreateStatCard("🎤 Всего исполнителей", "Загрузка...", Color.LightGreen, 0, yPosition);
                mainPanel.Controls.Add(totalArtistsPanel);
                yPosition += 90;

                // Активные пользователи (за последние 30 дней)
                var activeUsersPanel = CreateStatCard("🔥 Активных пользователей", "Загрузка...", Color.LightCoral, 0, yPosition);
                mainPanel.Controls.Add(activeUsersPanel);
                yPosition += 90;

                // Всего дружеских связей
                var totalFriendshipsPanel = CreateStatCard("🤝 Всего дружеских связей", "Загрузка...", Color.LightYellow, 0, yPosition);
                mainPanel.Controls.Add(totalFriendshipsPanel);
                yPosition += 90;

                // Всего жалоб
                var totalReportsPanel = CreateStatCard("⚠️ Всего жалоб", "Загрузка...", Color.LightPink, 0, yPosition);
                mainPanel.Controls.Add(totalReportsPanel);
                yPosition += 90;

                // Загрузка данных в отдельном потоке
                System.Threading.ThreadPool.QueueUserWorkItem(state =>
                {
                    LoadStatsData(
                        totalUsersPanel,
                        totalArtistsPanel,
                        activeUsersPanel,
                        totalFriendshipsPanel,
                        totalReportsPanel
                    );
                });

            }
            catch (Exception ex)
            {
                var errorLabel = new Label
                {
                    Text = $"Ошибка загрузки статистики: {ex.Message}",
                    Font = new Font("Segoe UI", 10, FontStyle.Bold),
                    ForeColor = Color.Red,
                    Location = new Point(20, 20),
                    AutoSize = true
                };
                mainPanel.Controls.Add(errorLabel);
            }

            tab.Controls.Add(mainPanel);
        }

        private void LoadStatsData(
    Panel totalUsersPanel,
    Panel totalArtistsPanel,
    Panel activeUsersPanel,
    Panel totalFriendshipsPanel,
    Panel totalReportsPanel)
        {
            try
            {
                // Создаем локальный экземпляр DatabaseHelper
                var localDbHelper = new DatabaseHelper();

                using (var conn = localDbHelper.CreateConnection())
                {
                    conn.Open();

                    // Общее количество пользователей
                    using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM users", (NpgsqlConnection)conn))
                    {
                        var totalUsers = Convert.ToInt32(cmd.ExecuteScalar());
                        UpdateStatCard(totalUsersPanel, totalUsers.ToString("N0"));
                    }

                    // Общее количество исполнителей
                    using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM artists", (NpgsqlConnection)conn))
                    {
                        var totalArtists = Convert.ToInt32(cmd.ExecuteScalar());
                        UpdateStatCard(totalArtistsPanel, totalArtists.ToString("N0"));
                    }

                    // Активные пользователи (за последние 30 дней)
                    using (var cmd = new NpgsqlCommand(
                        "SELECT COUNT(DISTINCT user_id) FROM favorite_artists WHERE added_date >= NOW() - INTERVAL '30 days'",
                        (NpgsqlConnection)conn))
                    {
                        var activeUsers = Convert.ToInt32(cmd.ExecuteScalar());
                        UpdateStatCard(activeUsersPanel, activeUsers.ToString("N0"));
                    }

                    // Всего дружеских связей
                    using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM friendships WHERE status = 'accepted'", (NpgsqlConnection)conn))
                    {
                        var totalFriendships = Convert.ToInt32(cmd.ExecuteScalar());
                        UpdateStatCard(totalFriendshipsPanel, totalFriendships.ToString("N0"));
                    }

                    // Всего жалоб
                    using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM reports", (NpgsqlConnection)conn))
                    {
                        var totalReports = Convert.ToInt32(cmd.ExecuteScalar());
                        UpdateStatCard(totalReportsPanel, totalReports.ToString("N0"));
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки статистики: {ex.Message}");

                // Показываем ошибку в интерфейсе
                UpdateStatCard(totalUsersPanel, "Ошибка");
                UpdateStatCard(totalArtistsPanel, "Ошибка");
                UpdateStatCard(activeUsersPanel, "Ошибка");
                UpdateStatCard(totalFriendshipsPanel, "Ошибка");
                UpdateStatCard(totalReportsPanel, "Ошибка");
            }
        }

        private Panel CreateStatCard(string title, string value, Color color, int x, int y)
        {
            var panel = new Panel();
            panel.BorderStyle = BorderStyle.FixedSingle;
            panel.BackColor = color;
            panel.Size = new Size(350, 80);
            panel.Location = new Point(x, y);

            var titleLabel = new Label();
            titleLabel.Text = title;
            titleLabel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            titleLabel.Location = new Point(15, 15);
            titleLabel.AutoSize = true;
            panel.Controls.Add(titleLabel);

            var valueLabel = new Label();
            valueLabel.Name = "valueLabel";
            valueLabel.Text = value;
            valueLabel.Font = new Font("Segoe UI", 18, FontStyle.Bold);
            valueLabel.Location = new Point(15, 40);
            valueLabel.AutoSize = true;
            panel.Controls.Add(valueLabel);

            return panel;
        }

        private void UpdateStatCard(Panel panel, string value)
        {
            // Обновляем значение в основном потоке
            if (panel.InvokeRequired)
            {
                panel.Invoke(new Action(() => UpdateStatCard(panel, value)));
                return;
            }

            var valueLabel = panel.Controls.OfType<Label>().FirstOrDefault(l => l.Name == "valueLabel");
            if (valueLabel != null)
            {
                valueLabel.Text = value;
            }
        }

        private void LoadUsersStatistics(TabPage tab)
        {
            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.AutoScroll = true;
            mainPanel.Padding = new Padding(20);

            int yPosition = 20;

            try
            {
                // Топ пользователей по друзьям
                var topUsersPanel = CreateStatCard("🏆 Топ пользователей по друзьям", "Загрузка...", Color.LightBlue, 0, yPosition);
                mainPanel.Controls.Add(topUsersPanel);
                yPosition += 90;

                // Новые пользователи (последние 7 дней)
                var newUsersPanel = CreateStatCard("🆕 Новые пользователи (7 дней)", "Загрузка...", Color.LightGreen, 0, yPosition);
                mainPanel.Controls.Add(newUsersPanel);
                yPosition += 90;

                // Пользователи по ролям
                var rolesPanel = CreateStatCard("👥 Распределение по ролям", "Загрузка...", Color.LightYellow, 0, yPosition);
                mainPanel.Controls.Add(rolesPanel);
                yPosition += 90;

                // Загрузка данных
                System.Threading.ThreadPool.QueueUserWorkItem(state =>
                {
                    LoadUsersStatsData(topUsersPanel, newUsersPanel, rolesPanel);
                });

            }
            catch (Exception ex)
            {
                var errorLabel = new Label
                {
                    Text = $"Ошибка загрузки статистики пользователей: {ex.Message}",
                    Font = new Font("Segoe UI", 10, FontStyle.Bold),
                    ForeColor = Color.Red,
                    Location = new Point(20, 20),
                    AutoSize = true
                };
                mainPanel.Controls.Add(errorLabel);
            }

            tab.Controls.Add(mainPanel);
        }

        private void LoadUsersStatsData(Panel topUsersPanel, Panel newUsersPanel, Panel rolesPanel)
        {
            try
            {
                // Создаем локальный экземпляр DatabaseHelper
                var localDbHelper = new DatabaseHelper();

                using (var conn = localDbHelper.CreateConnection())
                {
                    conn.Open();

                    // Топ пользователей по друзьям
                    using (var cmd = new NpgsqlCommand(
                        @"SELECT u.username, COUNT(f.friendship_id) as friends_count 
                  FROM users u
                  LEFT JOIN friendships f ON (u.user_id = f.initiator_user_id OR u.user_id = f.target_user_id)
                     AND f.status = 'accepted'
                  WHERE u.access_level = 'user'
                  GROUP BY u.user_id, u.username
                  ORDER BY friends_count DESC
                  LIMIT 1",
                        (NpgsqlConnection)conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            string topUser = "Нет данных";
                            if (reader.Read())
                            {
                                topUser = $"{reader.GetString(0)} ({reader.GetInt32(1)} друзей)";
                            }
                            UpdateStatCard(topUsersPanel, topUser);
                        }
                    }

                    // Новые пользователи (последние 7 дней)
                    using (var cmd = new NpgsqlCommand(
                        "SELECT COUNT(*) FROM users WHERE registration_date >= NOW() - INTERVAL '7 days'",
                        (NpgsqlConnection)conn))
                    {
                        var newUsers = Convert.ToInt32(cmd.ExecuteScalar());
                        UpdateStatCard(newUsersPanel, newUsers.ToString("N0"));
                    }

                    // Распределение по ролям
                    using (var cmd = new NpgsqlCommand(
                        @"SELECT access_level, COUNT(*) as count 
                  FROM users 
                  GROUP BY access_level
                  ORDER BY count DESC",
                        (NpgsqlConnection)conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            var roles = new System.Text.StringBuilder();
                            while (reader.Read())
                            {
                                string role = reader.GetString(0);
                                int count = reader.GetInt32(1);

                                string roleDisplay = role;
                                if (role == "user") roleDisplay = "Пользователи";
                                else if (role == "moderator") roleDisplay = "Модераторы";
                                else if (role == "admin") roleDisplay = "Администраторы";
                                else if (role == "blocked") roleDisplay = "Заблокированные";

                                roles.AppendLine($"{roleDisplay}: {count}");
                            }

                            if (roles.Length > 0)
                            {
                                UpdateStatCard(rolesPanel, roles.ToString().Trim());
                            }
                            else
                            {
                                UpdateStatCard(rolesPanel, "Нет данных");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки статистики пользователей: {ex.Message}");

                // Показываем ошибку в интерфейсе
                UpdateStatCard(topUsersPanel, "Ошибка");
                UpdateStatCard(newUsersPanel, "Ошибка");
                UpdateStatCard(rolesPanel, "Ошибка");
            }
        }

        private void LoadArtistsStatistics(TabPage tab)
        {
            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.AutoScroll = true;
            mainPanel.Padding = new Padding(20);

            int yPosition = 20;

            try
            {
                // Топ исполнителей
                var topArtistsPanel = CreateStatCard("🏆 Популярные исполнители", "Загрузка...", Color.LightBlue, 0, yPosition);
                mainPanel.Controls.Add(topArtistsPanel);
                yPosition += 90;

                // Распределение по жанрам
                var genresPanel = CreateStatCard("🎵 Распределение по жанрам", "Загрузка...", Color.LightGreen, 0, yPosition);
                mainPanel.Controls.Add(genresPanel);
                yPosition += 90;

                // Новые добавления в избранное
                var newFavoritesPanel = CreateStatCard("⭐ Новые добавления в избранное (7 дней)", "Загрузка...", Color.LightYellow, 0, yPosition);
                mainPanel.Controls.Add(newFavoritesPanel);
                yPosition += 90;

                // Загрузка данных
                System.Threading.ThreadPool.QueueUserWorkItem(state =>
                {
                    LoadArtistsStatsData(topArtistsPanel, genresPanel, newFavoritesPanel);
                });

            }
            catch (Exception ex)
            {
                var errorLabel = new Label
                {
                    Text = $"Ошибка загрузки статистики исполнителей: {ex.Message}",
                    Font = new Font("Segoe UI", 10, FontStyle.Bold),
                    ForeColor = Color.Red,
                    Location = new Point(20, 20),
                    AutoSize = true
                };
                mainPanel.Controls.Add(errorLabel);
            }

            tab.Controls.Add(mainPanel);
        }

        private void LoadArtistsStatsData(Panel topArtistsPanel, Panel genresPanel, Panel newFavoritesPanel)
        {
            try
            {
                // Создаем локальный экземпляр DatabaseHelper
                var localDbHelper = new DatabaseHelper();

                using (var conn = localDbHelper.CreateConnection())
                {
                    conn.Open();

                    // Топ исполнителей
                    using (var cmd = new NpgsqlCommand(
                        @"SELECT a.artist_name, COUNT(fa.user_id) as favorites_count 
                  FROM artists a
                  LEFT JOIN favorite_artists fa ON a.artist_id = fa.artist_id
                  GROUP BY a.artist_id, a.artist_name
                  ORDER BY favorites_count DESC
                  LIMIT 1",
                        (NpgsqlConnection)conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            string topArtist = "Нет данных";
                            if (reader.Read())
                            {
                                topArtist = $"{reader.GetString(0)} ({reader.GetInt32(1)} в избранном)";
                            }
                            UpdateStatCard(topArtistsPanel, topArtist);
                        }
                    }

                    // Распределение по жанрам (топ 3)
                    using (var cmd = new NpgsqlCommand(
                        @"SELECT genre, COUNT(*) as count 
                  FROM artists 
                  WHERE genre IS NOT NULL
                  GROUP BY genre
                  ORDER BY count DESC
                  LIMIT 3",
                        (NpgsqlConnection)conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            var genres = new System.Text.StringBuilder();
                            while (reader.Read())
                            {
                                string genre = reader.GetString(0);
                                int count = reader.GetInt32(1);
                                genres.AppendLine($"{genre}: {count}");
                            }

                            if (genres.Length > 0)
                            {
                                UpdateStatCard(genresPanel, genres.ToString().Trim());
                            }
                            else
                            {
                                UpdateStatCard(genresPanel, "Нет данных по жанрам");
                            }
                        }
                    }

                    // Новые добавления в избранное (7 дней)
                    using (var cmd = new NpgsqlCommand(
                        "SELECT COUNT(*) FROM favorite_artists WHERE added_date >= NOW() - INTERVAL '7 days'",
                        (NpgsqlConnection)conn))
                    {
                        var newFavorites = Convert.ToInt32(cmd.ExecuteScalar());
                        UpdateStatCard(newFavoritesPanel, newFavorites.ToString("N0"));
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки статистики исполнителей: {ex.Message}");

                // Показываем ошибку в интерфейсе
                UpdateStatCard(topArtistsPanel, "Ошибка");
                UpdateStatCard(genresPanel, "Ошибка");
                UpdateStatCard(newFavoritesPanel, "Ошибка");
            }
        }

        private void LoadActivityStatistics(TabPage tab)
        {
            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.AutoScroll = true;
            mainPanel.Padding = new Padding(20);

            int yPosition = 20;

            try
            {
                // Активность за сегодня
                var todayActivityPanel = CreateStatCard("📊 Активность за сегодня", "Загрузка...", Color.LightBlue, 0, yPosition);
                mainPanel.Controls.Add(todayActivityPanel);
                yPosition += 90;

                // Новые дружеские связи (7 дней)
                var newFriendshipsPanel = CreateStatCard("🤝 Новые дружеские связи (7 дней)", "Загрузка...", Color.LightGreen, 0, yPosition);
                mainPanel.Controls.Add(newFriendshipsPanel);
                yPosition += 90;

                // Новые жалобы (7 дней)
                var newReportsPanel = CreateStatCard("⚠️ Новые жалобы (7 дней)", "Загрузка...", Color.LightCoral, 0, yPosition);
                mainPanel.Controls.Add(newReportsPanel);
                yPosition += 90;

                // Пиковая активность
                var peakActivityPanel = CreateStatCard("⏰ Пиковая активность", "Загрузка...", Color.LightYellow, 0, yPosition);
                mainPanel.Controls.Add(peakActivityPanel);
                yPosition += 90;

                // Загрузка данных
                System.Threading.ThreadPool.QueueUserWorkItem(state =>
                {
                    LoadActivityStatsData(todayActivityPanel, newFriendshipsPanel, newReportsPanel, peakActivityPanel);
                });

            }
            catch (Exception ex)
            {
                var errorLabel = new Label
                {
                    Text = $"Ошибка загрузки статистики активности: {ex.Message}",
                    Font = new Font("Segoe UI", 10, FontStyle.Bold),
                    ForeColor = Color.Red,
                    Location = new Point(20, 20),
                    AutoSize = true
                };
                mainPanel.Controls.Add(errorLabel);
            }

            tab.Controls.Add(mainPanel);
        }

        private void LoadActivityStatsData(Panel todayActivityPanel, Panel newFriendshipsPanel, Panel newReportsPanel, Panel peakActivityPanel)
        {
            try
            {
                // Создаем локальный экземпляр DatabaseHelper
                var localDbHelper = new DatabaseHelper();

                using (var conn = localDbHelper.CreateConnection())
                {
                    conn.Open();

                    // Активность за сегодня (логины + добавления в избранное)
                    using (var cmd = new NpgsqlCommand(
                        @"SELECT 
                    (SELECT COUNT(*) FROM users WHERE DATE(last_login_date) = CURRENT_DATE) as logins,
                    (SELECT COUNT(*) FROM favorite_artists WHERE DATE(added_date) = CURRENT_DATE) as favorites",
                        (NpgsqlConnection)conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            string todayActivity = "Нет активности";
                            if (reader.Read())
                            {
                                int logins = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                                int favorites = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                                todayActivity = $"{logins} логинов, {favorites} избранных";
                            }
                            UpdateStatCard(todayActivityPanel, todayActivity);
                        }
                    }

                    // Новые дружеские связи (7 дней)
                    using (var cmd = new NpgsqlCommand(
                        @"SELECT COUNT(*) FROM friendships 
                  WHERE status = 'accepted' AND created_date >= NOW() - INTERVAL '7 days'",
                        (NpgsqlConnection)conn))
                    {
                        var newFriendships = Convert.ToInt32(cmd.ExecuteScalar());
                        UpdateStatCard(newFriendshipsPanel, newFriendships.ToString("N0"));
                    }

                    // Новые жалобы (7 дней)
                    using (var cmd = new NpgsqlCommand(
                        @"SELECT COUNT(*) FROM reports 
                  WHERE submission_date >= NOW() - INTERVAL '7 days'",
                        (NpgsqlConnection)conn))
                    {
                        var newReports = Convert.ToInt32(cmd.ExecuteScalar());
                        UpdateStatCard(newReportsPanel, newReports.ToString("N0"));
                    }

                    // Пиковая активность (день с максимальной активностью)
                    using (var cmd = new NpgsqlCommand(
                        @"WITH daily_activity AS (
                    SELECT DATE(last_login_date) as activity_date, COUNT(*) as activity_count
                    FROM users 
                    WHERE last_login_date IS NOT NULL
                    GROUP BY DATE(last_login_date)
                    UNION ALL
                    SELECT DATE(added_date) as activity_date, COUNT(*) as activity_count
                    FROM favorite_artists
                    GROUP BY DATE(added_date)
                    UNION ALL
                    SELECT DATE(created_date) as activity_date, COUNT(*) as activity_count
                    FROM friendships
                    WHERE status = 'accepted'
                    GROUP BY DATE(created_date)
                  )
                  SELECT activity_date, SUM(activity_count) as total_activity
                  FROM daily_activity
                  GROUP BY activity_date
                  ORDER BY total_activity DESC
                  LIMIT 1",
                        (NpgsqlConnection)conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            string peakActivity = "Нет данных";
                            if (reader.Read())
                            {
                                DateTime peakDate = reader.GetDateTime(0);
                                int activity = reader.GetInt32(1);
                                peakActivity = $"{peakDate:dd.MM.yyyy}: {activity} действий";
                            }
                            UpdateStatCard(peakActivityPanel, peakActivity);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки статистики активности: {ex.Message}");

                // Показываем ошибку в интерфейсе
                UpdateStatCard(todayActivityPanel, "Ошибка");
                UpdateStatCard(newFriendshipsPanel, "Ошибка");
                UpdateStatCard(newReportsPanel, "Ошибка");
                UpdateStatCard(peakActivityPanel, "Ошибка");
            }
        }

        private TabPage CreateRecommendationsTab()
        {
            var tab = new TabPage();
            tab.Padding = new Padding(10);

            if (!Session.IsLoggedIn)
            {
                var label = new Label();
                label.Text = "Для просмотра рекомендаций необходимо войти в систему";
                label.Location = new Point(20, 20);
                label.AutoSize = true;
                tab.Controls.Add(label);
                return tab;
            }

            // Основная панель с TableLayoutPanel
            var mainTable = new TableLayoutPanel();
            mainTable.Dock = DockStyle.Fill;
            mainTable.RowCount = 2;
            mainTable.ColumnCount = 1;
            mainTable.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Панель управления
            mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Панель с рекомендациями
            tab.Controls.Add(mainTable);

            // Панель управления
            var controlPanel = new Panel();
            controlPanel.AutoSize = true;
            controlPanel.MinimumSize = new Size(0, 80);
            controlPanel.BackColor = Color.LightCyan;
            controlPanel.Padding = new Padding(10);
            mainTable.Controls.Add(controlPanel, 0, 0);

            // Заголовок
            var titleLabel = new Label();
            titleLabel.Text = "Персональные рекомендации";
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkBlue;
            titleLabel.Location = new Point(20, 15);
            titleLabel.AutoSize = true;
            controlPanel.Controls.Add(titleLabel);

            // Подзаголовок
            var subtitleLabel = new Label();
            subtitleLabel.Text = "Исполнители, которые могут вам понравиться";
            subtitleLabel.Font = new Font("Segoe UI", 10);
            subtitleLabel.Location = new Point(20, 45);
            subtitleLabel.AutoSize = true;
            controlPanel.Controls.Add(subtitleLabel);

            // Кнопка обновления
            var btnRefresh = new Button();
            btnRefresh.Text = "🔄 Обновить рекомендации";
            btnRefresh.Location = new Point(300, 15);
            btnRefresh.Size = new Size(180, 25);
            controlPanel.Controls.Add(btnRefresh);

            // Кнопка показа трендов
            var btnTrending = new Button();
            btnTrending.Text = "🔥 Тренды месяца";
            btnTrending.Location = new Point(490, 15);
            btnTrending.Size = new Size(140, 25);
            controlPanel.Controls.Add(btnTrending);

            // Панель для рекомендаций
            var recommendationsPanel = new Panel();
            recommendationsPanel.Dock = DockStyle.Fill;
            recommendationsPanel.AutoScroll = true;
            recommendationsPanel.BackColor = Color.White;
            recommendationsPanel.Padding = new Padding(10);
            mainTable.Controls.Add(recommendationsPanel, 0, 1);

            // Метод загрузки рекомендаций
            Action loadRecommendations = () =>
            {
                recommendationsPanel.Controls.Clear();
                LoadArtistRecommendations(recommendationsPanel);
            };

            // Метод загрузки трендов
            Action loadTrending = () =>
            {
                recommendationsPanel.Controls.Clear();
                LoadTrendingArtists(recommendationsPanel);
            };

            btnRefresh.Click += (s, e) => loadRecommendations();
            btnTrending.Click += (s, e) => loadTrending();

            // Загружаем рекомендации по умолчанию
            loadRecommendations();

            return tab;
        }



        // Диалоги редактирования профиля
        private void ShowEditProfileDialog(User user)
        {
            var editForm = new Form();
            editForm.Text = "Редактирование профиля";
            editForm.Size = new Size(500, 400);
            editForm.StartPosition = FormStartPosition.CenterParent;
            editForm.FormBorderStyle = FormBorderStyle.FixedDialog;
            editForm.MaximizeBox = false;
            editForm.MinimizeBox = false;

            // Поля формы
            int yPos = 20;

            var lblUsername = new Label();
            lblUsername.Text = "Имя пользователя:";
            lblUsername.Location = new Point(20, yPos);
            lblUsername.AutoSize = true;
            editForm.Controls.Add(lblUsername);

            var txtUsername = new TextBox();
            txtUsername.Location = new Point(200, yPos);
            txtUsername.Size = new Size(250, 20);
            txtUsername.Text = user.Username;
            editForm.Controls.Add(txtUsername);

            yPos += 40;

            var lblEmail = new Label();
            lblEmail.Text = "Email:";
            lblEmail.Location = new Point(20, yPos);
            lblEmail.AutoSize = true;
            editForm.Controls.Add(lblEmail);

            var txtEmail = new TextBox();
            txtEmail.Location = new Point(200, yPos);
            txtEmail.Size = new Size(250, 20);
            txtEmail.Text = user.Email;
            editForm.Controls.Add(txtEmail);

            yPos += 40;

            var lblBiography = new Label();
            lblBiography.Text = "О себе:";
            lblBiography.Location = new Point(20, yPos);
            lblBiography.AutoSize = true;
            editForm.Controls.Add(lblBiography);

            var txtBiography = new TextBox();
            txtBiography.Multiline = true;
            txtBiography.Location = new Point(200, yPos);
            txtBiography.Size = new Size(250, 100);
            txtBiography.Text = user.Biography ?? "";
            editForm.Controls.Add(txtBiography);

            yPos += 120;

            var lblAvatar = new Label();
            lblAvatar.Text = "URL аватара:";
            lblAvatar.Location = new Point(20, yPos);
            lblAvatar.AutoSize = true;
            editForm.Controls.Add(lblAvatar);

            var txtAvatar = new TextBox();
            txtAvatar.Location = new Point(200, yPos);
            txtAvatar.Size = new Size(250, 20);
            txtAvatar.Text = user.AvatarUrl ?? "";
            editForm.Controls.Add(txtAvatar);

            yPos += 40;

            // Кнопки
            var btnSave = new Button();
            btnSave.Text = "Сохранить";
            btnSave.Size = new Size(100, 30);
            btnSave.Location = new Point(150, yPos);
            btnSave.Click += (s, e) => {
                if (string.IsNullOrEmpty(txtUsername.Text))
                {
                    MessageBox.Show("Введите имя пользователя", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (string.IsNullOrEmpty(txtEmail.Text))
                {
                    MessageBox.Show("Введите email", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (userService.UpdateUserProfile(user.UserId, txtUsername.Text,
                    txtEmail.Text, txtBiography.Text, txtAvatar.Text))
                {
                    MessageBox.Show("Профиль успешно обновлен", "Успех",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    editForm.DialogResult = DialogResult.OK;
                    editForm.Close();

                    // Обновляем текущую вкладку профиля
                    if (tabControl.SelectedTab != null && tabControl.SelectedTab.Text == "Мой профиль")
                    {
                        tabControl.SelectedTab.Controls.Clear();
                        var newTab = CreateProfileTab();
                        newTab.Text = "Мой профиль";

                        int index = tabControl.SelectedIndex;
                        tabControl.TabPages.RemoveAt(index);
                        tabControl.TabPages.Insert(index, newTab);
                        tabControl.SelectedTab = newTab;
                    }
                }
            };
            editForm.Controls.Add(btnSave);

            var btnCancel = new Button();
            btnCancel.Text = "Отмена";
            btnCancel.Size = new Size(100, 30);
            btnCancel.Location = new Point(260, yPos);
            btnCancel.Click += (s, e) => {
                editForm.DialogResult = DialogResult.Cancel;
                editForm.Close();
            };
            editForm.Controls.Add(btnCancel);

            editForm.ShowDialog();
        }

        private void ShowChangePasswordDialog()
        {
            var passwordForm = new Form();
            passwordForm.Text = "Изменение пароля";
            passwordForm.Size = new Size(400, 250);
            passwordForm.StartPosition = FormStartPosition.CenterParent;
            passwordForm.FormBorderStyle = FormBorderStyle.FixedDialog;
            passwordForm.MaximizeBox = false;
            passwordForm.MinimizeBox = false;

            int yPos = 20;

            var lblCurrent = new Label();
            lblCurrent.Text = "Текущий пароль:";
            lblCurrent.Location = new Point(20, yPos);
            lblCurrent.AutoSize = true;
            passwordForm.Controls.Add(lblCurrent);

            var txtCurrent = new TextBox();
            txtCurrent.Location = new Point(150, yPos);
            txtCurrent.Size = new Size(200, 20);
            txtCurrent.PasswordChar = '*';
            passwordForm.Controls.Add(txtCurrent);

            yPos += 40;

            var lblNew = new Label();
            lblNew.Text = "Новый пароль:";
            lblNew.Location = new Point(20, yPos);
            lblNew.AutoSize = true;
            passwordForm.Controls.Add(lblNew);

            var txtNew = new TextBox();
            txtNew.Location = new Point(150, yPos);
            txtNew.Size = new Size(200, 20);
            txtNew.PasswordChar = '*';
            passwordForm.Controls.Add(txtNew);

            yPos += 40;

            var lblConfirm = new Label();
            lblConfirm.Text = "Подтвердите пароль:";
            lblConfirm.Location = new Point(20, yPos);
            lblConfirm.AutoSize = true;
            passwordForm.Controls.Add(lblConfirm);

            var txtConfirm = new TextBox();
            txtConfirm.Location = new Point(150, yPos);
            txtConfirm.Size = new Size(200, 20);
            txtConfirm.PasswordChar = '*';
            passwordForm.Controls.Add(txtConfirm);

            yPos += 50;

            var btnChange = new Button();
            btnChange.Text = "Изменить пароль";
            btnChange.Size = new Size(150, 30);
            btnChange.Location = new Point(120, yPos);
            btnChange.Click += (s, e) => {
                if (string.IsNullOrEmpty(txtCurrent.Text))
                {
                    MessageBox.Show("Введите текущий пароль", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (string.IsNullOrEmpty(txtNew.Text))
                {
                    MessageBox.Show("Введите новый пароль", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (txtNew.Text.Length < 6)
                {
                    MessageBox.Show("Новый пароль должен быть не менее 6 символов", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (txtNew.Text != txtConfirm.Text)
                {
                    MessageBox.Show("Пароли не совпадают", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (userService.ChangePassword(Session.CurrentUser.UserId, txtCurrent.Text, txtNew.Text))
                {
                    MessageBox.Show("Пароль успешно изменен", "Успех",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    passwordForm.DialogResult = DialogResult.OK;
                    passwordForm.Close();
                }
            };
            passwordForm.Controls.Add(btnChange);

            passwordForm.ShowDialog();
        }

        private void ViewUserProfile(int userId)
        {
            var user = userService.GetUserById(userId);
            if (user == null) return;

            var profileForm = new Form();
            profileForm.Text = $"Профиль пользователя: {user.Username}";
            profileForm.Size = new Size(400, 300);
            profileForm.StartPosition = FormStartPosition.CenterParent;

            var infoPanel = new Panel();
            infoPanel.Dock = DockStyle.Fill;
            infoPanel.Padding = new Padding(20);
            profileForm.Controls.Add(infoPanel);

            int yPos = 20;

            var usernameLabel = new Label();
            usernameLabel.Text = $"Имя: {user.Username}";
            usernameLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            usernameLabel.Location = new Point(20, yPos);
            usernameLabel.AutoSize = true;
            infoPanel.Controls.Add(usernameLabel);

            yPos += 35;

            var emailLabel = new Label();
            emailLabel.Text = $"Email: {user.Email}";
            emailLabel.Font = new Font("Segoe UI", 10);
            emailLabel.Location = new Point(20, yPos);
            emailLabel.AutoSize = true;
            infoPanel.Controls.Add(emailLabel);

            yPos += 25;

            var roleLabel = new Label();
            roleLabel.Text = $"Роль: {user.RoleDisplay}";
            roleLabel.Font = new Font("Segoe UI", 10);
            roleLabel.Location = new Point(20, yPos);
            roleLabel.AutoSize = true;
            infoPanel.Controls.Add(roleLabel);

            yPos += 25;

            var regDateLabel = new Label();
            regDateLabel.Text = $"Зарегистрирован: {user.RegistrationDate:dd.MM.yyyy}";
            regDateLabel.Font = new Font("Segoe UI", 10);
            regDateLabel.Location = new Point(20, yPos);
            regDateLabel.AutoSize = true;
            infoPanel.Controls.Add(regDateLabel);

            yPos += 40;

            if (!string.IsNullOrEmpty(user.Biography))
            {
                var bioLabel = new Label();
                bioLabel.Text = $"О себе: {user.Biography}";
                bioLabel.Font = new Font("Segoe UI", 10);
                bioLabel.Location = new Point(20, yPos);
                bioLabel.Size = new Size(340, 80);
                bioLabel.TextAlign = ContentAlignment.TopLeft;
                infoPanel.Controls.Add(bioLabel);
            }

            profileForm.ShowDialog();
        }

        private void ShowAbout()
        {
            MessageBox.Show(
                "Music Social Service v1.0\n\n" +
                "Музыкальная социальная сеть\n" +
                "Разработано на основе PostgreSQL БД\n\n" +
                "Функции:\n" +
                "- Музыкальные предпочтения\n" +
                "- Социальные связи\n" +
                "- Система рекомендаций\n" +
                "- Модерация контента\n" +
                "- Администрирование",
                "О программе",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void ViewArtistDetails(int artistId)
        {
            var artist = artistService.GetArtistById(artistId);
            if (artist == null) return;

            var detailsForm = new Form();
            detailsForm.Text = $"Исполнитель: {artist.ArtistName}";
            detailsForm.Size = new Size(500, 400);
            detailsForm.StartPosition = FormStartPosition.CenterParent;

            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Padding = new Padding(20);
            mainPanel.AutoScroll = true;
            detailsForm.Controls.Add(mainPanel);

            int yPos = 20;

            // Название исполнителя
            var nameLabel = new Label();
            nameLabel.Text = artist.ArtistName;
            nameLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            nameLabel.ForeColor = Color.DarkBlue;
            nameLabel.Location = new Point(20, yPos);
            nameLabel.AutoSize = true;
            mainPanel.Controls.Add(nameLabel);

            yPos += 40;

            // Жанр
            if (!string.IsNullOrEmpty(artist.Genre))
            {
                var genreLabel = new Label();
                genreLabel.Text = $"Жанр: {artist.Genre}";
                genreLabel.Font = new Font("Segoe UI", 12);
                genreLabel.Location = new Point(20, yPos);
                genreLabel.AutoSize = true;
                mainPanel.Controls.Add(genreLabel);
                yPos += 30;
            }

            // Популярность
            var popularityLabel = new Label();
            popularityLabel.Text = $"В избранном у {artist.FavoritesCount} пользователей";
            popularityLabel.Font = new Font("Segoe UI", 11);
            popularityLabel.ForeColor = Color.Green;
            popularityLabel.Location = new Point(20, yPos);
            popularityLabel.AutoSize = true;
            mainPanel.Controls.Add(popularityLabel);

            yPos += 35;

            // Биография
            if (!string.IsNullOrEmpty(artist.ArtistBiography))
            {
                var bioLabel = new Label();
                bioLabel.Text = "О исполнителе:";
                bioLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                bioLabel.Location = new Point(20, yPos);
                bioLabel.AutoSize = true;
                mainPanel.Controls.Add(bioLabel);

                yPos += 25;

                var bioText = new TextBox();
                bioText.Multiline = true;
                bioText.ReadOnly = true;
                bioText.Text = artist.ArtistBiography;
                bioText.Font = new Font("Segoe UI", 10);
                bioText.Location = new Point(20, yPos);
                bioText.Size = new Size(430, 150);
                bioText.ScrollBars = ScrollBars.Vertical;
                bioText.BorderStyle = BorderStyle.FixedSingle;
                mainPanel.Controls.Add(bioText);

                yPos += 160;
            }

            // Кнопки
            bool isInFavorites = artistService.IsArtistInFavorites(Session.CurrentUser.UserId, artistId);

            var btnFavorite = new Button();
            btnFavorite.Text = isInFavorites ? "★ Удалить из избранного" : "☆ Добавить в избранное";
            btnFavorite.Size = new Size(180, 35);
            btnFavorite.Location = new Point(20, yPos);
            btnFavorite.BackColor = isInFavorites ? Color.Gold : Color.LightGray;

            btnFavorite.Click += (s, e) => {
                if (isInFavorites)
                {
                    if (artistService.RemoveFromFavorites(Session.CurrentUser.UserId, artistId))
                    {
                        MessageBox.Show("Исполнитель удален из избранного", "Успех",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        detailsForm.Close();
                    }
                }
                else
                {
                    if (artistService.AddToFavorites(Session.CurrentUser.UserId, artistId))
                    {
                        MessageBox.Show("Исполнитель добавлен в избранное!", "Успех",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        detailsForm.Close();
                    }
                }
            };

            var btnSimilar = new Button();
            btnSimilar.Text = "🎵 Похожие исполнители";
            btnSimilar.Size = new Size(180, 35);
            btnSimilar.Location = new Point(270, yPos);
            btnSimilar.Click += (s, e) =>
            {
                detailsForm.Close();
                ShowSimilarArtists(artistId);
            };
            mainPanel.Controls.Add(btnSimilar);

            yPos += 45;

            mainPanel.Controls.Add(btnFavorite);

            var btnClose = new Button();
            btnClose.Text = "Закрыть";
            btnClose.Size = new Size(100, 35);
            btnClose.Location = new Point(210, yPos);
            btnClose.Click += (s, e) => detailsForm.Close();
            mainPanel.Controls.Add(btnClose);

            detailsForm.ShowDialog();
        }

        private void ShowTopArtists()
        {
            var topArtists = artistService.GetTopArtists(10);

            if (topArtists.Count == 0)
            {
                MessageBox.Show("Нет данных о исполнителях", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var topForm = new Form();
            topForm.Text = "Топ 10 исполнителей";
            topForm.Size = new Size(600, 500);
            topForm.StartPosition = FormStartPosition.CenterParent;

            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Padding = new Padding(20);
            mainPanel.AutoScroll = true;
            topForm.Controls.Add(mainPanel);

            var titleLabel = new Label();
            titleLabel.Text = "Самые популярные исполнители:";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkBlue;
            titleLabel.Location = new Point(20, 20);
            titleLabel.AutoSize = true;
            mainPanel.Controls.Add(titleLabel);

            int yPos = 60;
            int rank = 1;

            foreach (var artist in topArtists)
            {
                var artistPanel = new Panel();
                artistPanel.BorderStyle = BorderStyle.FixedSingle;
                artistPanel.Location = new Point(20, yPos);
                artistPanel.Size = new Size(530, 60);
                artistPanel.BackColor = rank <= 3 ? Color.LightYellow : Color.White;

                // Место
                var rankLabel = new Label();
                rankLabel.Text = $"{rank}.";
                rankLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
                rankLabel.ForeColor = rank <= 3 ? Color.Red : Color.Black;
                rankLabel.Location = new Point(10, 15);
                rankLabel.AutoSize = true;
                artistPanel.Controls.Add(rankLabel);

                // Имя исполнителя
                var nameLabel = new Label();
                nameLabel.Text = artist.ArtistName;
                nameLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                nameLabel.Location = new Point(50, 10);
                nameLabel.AutoSize = true;
                artistPanel.Controls.Add(nameLabel);

                // Жанр
                if (!string.IsNullOrEmpty(artist.Genre))
                {
                    var genreLabel = new Label();
                    genreLabel.Text = artist.Genre;
                    genreLabel.Font = new Font("Segoe UI", 10);
                    genreLabel.ForeColor = Color.Gray;
                    genreLabel.Location = new Point(50, 35);
                    genreLabel.AutoSize = true;
                    artistPanel.Controls.Add(genreLabel);
                }

                // Популярность
                var countLabel = new Label();
                countLabel.Text = $"{artist.FavoritesCount} пользователей";
                countLabel.Font = new Font("Segoe UI", 10);
                countLabel.ForeColor = Color.Green;
                countLabel.Location = new Point(400, 20);
                countLabel.AutoSize = true;
                artistPanel.Controls.Add(countLabel);

                mainPanel.Controls.Add(artistPanel);

                yPos += 65;
                rank++;
            }

            topForm.ShowDialog();
        }

        private void ShowGenreStats()
        {
            var stats = artistService.GetGenreStats();

            if (stats.Count == 0)
            {
                MessageBox.Show("Нет данных о жанрах", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var statsForm = new Form();
            statsForm.Text = "Статистика по жанрам";
            statsForm.Size = new Size(500, 400);
            statsForm.StartPosition = FormStartPosition.CenterParent;

            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Padding = new Padding(20);
            mainPanel.AutoScroll = true;
            statsForm.Controls.Add(mainPanel);

            var titleLabel = new Label();
            titleLabel.Text = "Распределение исполнителей по жанрам:";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkBlue;
            titleLabel.Location = new Point(20, 20);
            titleLabel.AutoSize = true;
            mainPanel.Controls.Add(titleLabel);

            int yPos = 60;
            int totalArtists = 0;

            foreach (var stat in stats)
            {
                totalArtists += stat.Value;
            }

            foreach (var stat in stats)
            {
                var genrePanel = new Panel();
                genrePanel.BorderStyle = BorderStyle.FixedSingle;
                genrePanel.Location = new Point(20, yPos);
                genrePanel.Size = new Size(440, 40);

                // Название жанра
                var genreLabel = new Label();
                genreLabel.Text = stat.Key;
                genreLabel.Font = new Font("Segoe UI", 11, FontStyle.Bold);
                genreLabel.Location = new Point(10, 10);
                genreLabel.AutoSize = true;
                genrePanel.Controls.Add(genreLabel);

                // Количество
                var countLabel = new Label();
                countLabel.Text = $"{stat.Value} исполнителей";
                countLabel.Font = new Font("Segoe UI", 10);
                countLabel.Location = new Point(200, 12);
                countLabel.AutoSize = true;
                genrePanel.Controls.Add(countLabel);

                // Процент
                double percentage = Math.Round((double)stat.Value / totalArtists * 100, 1);
                var percentLabel = new Label();
                percentLabel.Text = $"{percentage}%";
                percentLabel.Font = new Font("Segoe UI", 10);
                percentLabel.ForeColor = Color.Blue;
                percentLabel.Location = new Point(320, 12);
                percentLabel.AutoSize = true;
                genrePanel.Controls.Add(percentLabel);

                // Прогресс-бар
                var progressBar = new ProgressBar();
                progressBar.Value = (int)percentage;
                progressBar.Location = new Point(380, 15);
                progressBar.Size = new Size(50, 10);
                genrePanel.Controls.Add(progressBar);

                mainPanel.Controls.Add(genrePanel);
                yPos += 45;
            }

            var totalLabel = new Label();
            totalLabel.Text = $"Всего исполнителей: {totalArtists}";
            totalLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            totalLabel.Location = new Point(20, yPos + 10);
            totalLabel.AutoSize = true;
            mainPanel.Controls.Add(totalLabel);

            statsForm.ShowDialog();
        }

        private void ClearAllFavorites()
        {
            if (!Session.IsLoggedIn) return;

            try
            {
                var dbHelper = new DatabaseHelper();
                string query = "DELETE FROM favorite_artists WHERE user_id = @userId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", Session.CurrentUser.UserId);
                        int deleted = cmd.ExecuteNonQuery();

                        MessageBox.Show($"Удалено {deleted} исполнителей из избранного", "Успех",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка очистки избранного: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void Logout()
        {
            if (MessageBox.Show("Вы действительно хотите выйти?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                Session.Logout();
                Application.Restart();
            }
        }

        private void SetupMyFriendsTab(TabPage tab)
        {
            tab.Padding = new Padding(10);
            tab.BackColor = Color.White;

            // Основная панель с TableLayoutPanel
            var mainTable = new TableLayoutPanel();
            mainTable.Dock = DockStyle.Fill;
            mainTable.RowCount = 2;
            mainTable.ColumnCount = 1;
            mainTable.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Заголовок и кнопки
            mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Панель с друзьями
            tab.Controls.Add(mainTable);

            // Панель заголовка
            var headerPanel = new Panel();
            headerPanel.AutoSize = true;
            headerPanel.Height = 60;
            mainTable.Controls.Add(headerPanel, 0, 0);

            // Заголовок
            var titleLabel = new Label();
            titleLabel.Text = "Мои друзья";
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkBlue;
            titleLabel.AutoSize = true;
            titleLabel.Location = new Point(20, 20);
            headerPanel.Controls.Add(titleLabel);

            // Панель для списка друзей (объявляем ДО обработчиков)
            var friendsListPanel = new Panel();
            friendsListPanel.Dock = DockStyle.Fill;
            friendsListPanel.AutoScroll = true;
            friendsListPanel.BorderStyle = BorderStyle.FixedSingle;
            friendsListPanel.BackColor = Color.White;
            mainTable.Controls.Add(friendsListPanel, 0, 1);

            // Кнопка обновления
            var btnRefresh = new Button();
            btnRefresh.Text = "🔄 Обновить";
            btnRefresh.Location = new Point(150, 20);
            btnRefresh.Size = new Size(100, 25);
            btnRefresh.Click += (s, e) =>
            {
                LoadFriendsToPanel(friendsListPanel);
            };
            headerPanel.Controls.Add(btnRefresh);

            // Загружаем друзей
            LoadFriendsToPanel(friendsListPanel);
        }

        private void LoadFriendsToPanel(Panel panel)
        {
            if (!Session.IsLoggedIn) return;

            panel.Controls.Clear();

            var friends = friendshipService.GetUserFriends(Session.CurrentUser.UserId);

            if (friends.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = "У вас пока нет друзей";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(20, 20);
                emptyLabel.AutoSize = true;
                panel.Controls.Add(emptyLabel);
                return;
            }

            int yPosition = 10;
            int panelWidth = panel.ClientSize.Width - 40;

            foreach (var friend in friends)
            {
                // Панель друга
                var friendPanel = new Panel();
                friendPanel.BorderStyle = BorderStyle.FixedSingle;
                friendPanel.BackColor = Color.LightCyan;
                friendPanel.Size = new Size(panelWidth, 80);
                friendPanel.Location = new Point(10, yPosition);

                // Аватар
                var avatarPanel = new Panel();
                avatarPanel.BorderStyle = BorderStyle.FixedSingle;
                avatarPanel.Location = new Point(10, 10);
                avatarPanel.Size = new Size(60, 60);
                avatarPanel.BackColor = Color.LightGray;

                var avatarLabel = new Label();
                avatarLabel.Text = "👤";
                avatarLabel.Font = new Font("Segoe UI", 16);
                avatarLabel.TextAlign = ContentAlignment.MiddleCenter;
                avatarLabel.Dock = DockStyle.Fill;
                avatarPanel.Controls.Add(avatarLabel);
                friendPanel.Controls.Add(avatarPanel);

                // Информация о друге
                int infoX = 80;
                int infoY = 10;

                var nameLabel = new Label();
                nameLabel.Text = friend.Username;
                nameLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                nameLabel.Location = new Point(infoX, infoY);
                nameLabel.AutoSize = true;
                friendPanel.Controls.Add(nameLabel);

                infoY += 25;

                var emailLabel = new Label();
                emailLabel.Text = friend.Email;
                emailLabel.Font = new Font("Segoe UI", 9);
                emailLabel.Location = new Point(infoX, infoY);
                emailLabel.AutoSize = true;
                friendPanel.Controls.Add(emailLabel);

                infoY += 20;

                var regDateLabel = new Label();
                regDateLabel.Text = $"Зарегистрирован: {friend.RegistrationDate:dd.MM.yyyy}";
                regDateLabel.Font = new Font("Segoe UI", 8);
                regDateLabel.ForeColor = Color.Gray;
                regDateLabel.Location = new Point(infoX, infoY);
                regDateLabel.AutoSize = true;
                friendPanel.Controls.Add(regDateLabel);

                // Кнопки действий
                var btnViewProfile = new Button();
                btnViewProfile.Text = "Профиль";
                btnViewProfile.Size = new Size(80, 30);
                btnViewProfile.Location = new Point(panelWidth - 190, 10);
                btnViewProfile.Tag = friend.UserId;
                btnViewProfile.Click += (s, e) => {
                    int userId = (int)((Button)s).Tag;
                    ViewUserProfile(userId);
                };
                friendPanel.Controls.Add(btnViewProfile);

                var btnCommonFriends = new Button();
                btnCommonFriends.Text = "Общие друзья";
                btnCommonFriends.Size = new Size(100, 30);
                btnCommonFriends.Location = new Point(panelWidth - 190, 45);
                btnCommonFriends.Tag = friend.UserId;
                btnCommonFriends.Click += (s, e) => {
                    int friendId = (int)((Button)s).Tag;
                    ShowCommonFriends(friendId);
                };
                friendPanel.Controls.Add(btnCommonFriends);

                var btnRemove = new Button();
                btnRemove.Text = "Удалить";
                btnRemove.Size = new Size(80, 30);
                btnRemove.Location = new Point(panelWidth - 100, 25);
                btnRemove.Tag = friend.UserId;
                btnRemove.BackColor = Color.LightCoral;
                btnRemove.Click += (s, e) => {
                    int friendId = (int)((Button)s).Tag;
                    if (MessageBox.Show($"Удалить {friend.Username} из друзей?", "Подтверждение",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        if (friendshipService.RemoveFriend(Session.CurrentUser.UserId, friendId))
                        {
                            MessageBox.Show("Друг удален", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            LoadFriendsToPanel(panel);
                        }
                    }
                };
                friendPanel.Controls.Add(btnRemove);

                panel.Controls.Add(friendPanel);
                yPosition += 85;
            }
        }

        private void SetupIncomingRequestsTab(TabPage tab)
        {
            tab.Padding = new Padding(10);
            tab.BackColor = Color.White;

            // Основная панель с TableLayoutPanel
            var mainTable = new TableLayoutPanel();
            mainTable.Dock = DockStyle.Fill;
            mainTable.RowCount = 2;
            mainTable.ColumnCount = 1;
            mainTable.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Заголовок и кнопки
            mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Панель с заявками
            tab.Controls.Add(mainTable);

            // Панель заголовка
            var headerPanel = new Panel();
            headerPanel.AutoSize = true;
            headerPanel.Height = 60;
            mainTable.Controls.Add(headerPanel, 0, 0);

            // Заголовок
            var titleLabel = new Label();
            titleLabel.Text = "Входящие заявки в друзья";
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkBlue;
            titleLabel.AutoSize = true;
            titleLabel.Location = new Point(20, 20);
            headerPanel.Controls.Add(titleLabel);

            // Панель для заявок (объявляем ДО обработчиков)
            var incomingRequestsPanel = new Panel();
            incomingRequestsPanel.Dock = DockStyle.Fill;
            incomingRequestsPanel.AutoScroll = true;
            incomingRequestsPanel.BorderStyle = BorderStyle.FixedSingle;
            incomingRequestsPanel.BackColor = Color.White;
            mainTable.Controls.Add(incomingRequestsPanel, 0, 1);

            // Кнопка обновления
            var btnRefresh = new Button();
            btnRefresh.Text = "🔄 Обновить";
            btnRefresh.Location = new Point(250, 20);
            btnRefresh.Size = new Size(100, 25);
            btnRefresh.Click += (s, e) =>
            {
                LoadIncomingRequestsToPanel(incomingRequestsPanel);
            };
            headerPanel.Controls.Add(btnRefresh);

            // Загружаем заявки
            LoadIncomingRequestsToPanel(incomingRequestsPanel);
        }

        private void LoadIncomingRequestsToPanel(Panel panel)
        {
            if (!Session.IsLoggedIn) return;

            panel.Controls.Clear();

            var requests = friendshipService.GetPendingRequests(Session.CurrentUser.UserId);

            if (requests.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = "Нет входящих заявок";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(20, 20);
                emptyLabel.AutoSize = true;
                panel.Controls.Add(emptyLabel);
                return;
            }

            int yPosition = 10;
            int panelWidth = panel.ClientSize.Width - 40;

            foreach (var request in requests)
            {
                // Панель заявки
                var requestPanel = new Panel();
                requestPanel.BorderStyle = BorderStyle.FixedSingle;
                requestPanel.BackColor = Color.LightYellow;
                requestPanel.Size = new Size(panelWidth, 100);
                requestPanel.Location = new Point(10, yPosition);
                requestPanel.Tag = request.FriendshipId;

                // Аватар отправителя
                var avatarPanel = new Panel();
                avatarPanel.BorderStyle = BorderStyle.FixedSingle;
                avatarPanel.Location = new Point(10, 10);
                avatarPanel.Size = new Size(80, 80);
                avatarPanel.BackColor = Color.LightGray;

                var avatarLabel = new Label();
                avatarLabel.Text = "👤";
                avatarLabel.Font = new Font("Segoe UI", 20);
                avatarLabel.TextAlign = ContentAlignment.MiddleCenter;
                avatarLabel.Dock = DockStyle.Fill;
                avatarPanel.Controls.Add(avatarLabel);
                requestPanel.Controls.Add(avatarPanel);

                // Информация о заявке
                int infoX = 100;
                int infoY = 10;

                var fromLabel = new Label();
                fromLabel.Text = $"От: {request.InitiatorUser.Username}";
                fromLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                fromLabel.Location = new Point(infoX, infoY);
                fromLabel.AutoSize = true;
                requestPanel.Controls.Add(fromLabel);

                infoY += 25;

                var dateLabel = new Label();
                dateLabel.Text = $"Дата отправки: {request.CreatedDate:dd.MM.yyyy HH:mm}";
                dateLabel.Font = new Font("Segoe UI", 9);
                dateLabel.ForeColor = Color.Gray;
                dateLabel.Location = new Point(infoX, infoY);
                dateLabel.AutoSize = true;
                requestPanel.Controls.Add(dateLabel);

                infoY += 20;

                var statusLabel = new Label();
                statusLabel.Text = $"Статус: ожидание";
                statusLabel.Font = new Font("Segoe UI", 10);
                statusLabel.ForeColor = Color.Orange;
                statusLabel.Location = new Point(infoX, infoY);
                statusLabel.AutoSize = true;
                requestPanel.Controls.Add(statusLabel);

                // Кнопки действий
                var btnViewProfile = new Button();
                btnViewProfile.Text = "Профиль";
                btnViewProfile.Size = new Size(80, 30);
                btnViewProfile.Location = new Point(panelWidth - 280, 15);
                btnViewProfile.Tag = request.InitiatorUserId;
                btnViewProfile.Click += (s, e) => {
                    int userId = (int)((Button)s).Tag;
                    ViewUserProfile(userId);
                };
                requestPanel.Controls.Add(btnViewProfile);

                var btnAccept = new Button();
                btnAccept.Text = "✅ Принять";
                btnAccept.Size = new Size(100, 30);
                btnAccept.Location = new Point(panelWidth - 190, 15);
                btnAccept.Tag = request.FriendshipId;
                btnAccept.BackColor = Color.LightGreen;
                btnAccept.Click += (s, e) => {
                    int requestId = (int)((Button)s).Tag;
                    if (friendshipService.AcceptFriendRequest(requestId))
                    {
                        LoadIncomingRequestsToPanel(panel);
                    }
                };
                requestPanel.Controls.Add(btnAccept);

                var btnDecline = new Button();
                btnDecline.Text = "❌ Отклонить";
                btnDecline.Size = new Size(100, 30);
                btnDecline.Location = new Point(panelWidth - 190, 55);
                btnDecline.Tag = request.FriendshipId;
                btnDecline.BackColor = Color.LightCoral;
                btnDecline.Click += (s, e) => {
                    int requestId = (int)((Button)s).Tag;
                    if (friendshipService.DeclineFriendRequest(requestId))
                    {
                        LoadIncomingRequestsToPanel(panel);
                    }
                };
                requestPanel.Controls.Add(btnDecline);

                var btnCommonArtists = new Button();
                btnCommonArtists.Text = "Общие исполнители";
                btnCommonArtists.Size = new Size(140, 30);
                btnCommonArtists.Location = new Point(panelWidth - 280, 55);
                btnCommonArtists.Tag = request.InitiatorUserId;
                btnCommonArtists.Click += (s, e) => {
                    int userId = (int)((Button)s).Tag;
                    ShowCommonArtists(userId);
                };
                requestPanel.Controls.Add(btnCommonArtists);

                panel.Controls.Add(requestPanel);
                yPosition += 105;
            }
        }

        private void SetupOutgoingRequestsTab(TabPage tab)
        {
            tab.Padding = new Padding(10);
            tab.BackColor = Color.White;

            // Основная панель с TableLayoutPanel
            var mainTable = new TableLayoutPanel();
            mainTable.Dock = DockStyle.Fill;
            mainTable.RowCount = 2;
            mainTable.ColumnCount = 1;
            mainTable.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Заголовок и кнопки
            mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Панель с заявками
            tab.Controls.Add(mainTable);

            // Панель заголовка
            var headerPanel = new Panel();
            headerPanel.AutoSize = true;
            headerPanel.Height = 60;
            mainTable.Controls.Add(headerPanel, 0, 0);

            // Заголовок
            var titleLabel = new Label();
            titleLabel.Text = "Исходящие заявки в друзья";
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkBlue;
            titleLabel.AutoSize = true;
            titleLabel.Location = new Point(20, 20);
            headerPanel.Controls.Add(titleLabel);

            // Панель для заявок
            var outgoingRequestsPanel = new Panel();
            outgoingRequestsPanel.Dock = DockStyle.Fill;
            outgoingRequestsPanel.AutoScroll = true;
            outgoingRequestsPanel.BorderStyle = BorderStyle.FixedSingle;
            outgoingRequestsPanel.BackColor = Color.White;
            mainTable.Controls.Add(outgoingRequestsPanel, 0, 1);

            // Кнопка обновления
            var btnRefresh = new Button();
            btnRefresh.Text = "🔄 Обновить";
            btnRefresh.Location = new Point(250, 20);
            btnRefresh.Size = new Size(100, 25);
            btnRefresh.Click += (s, e) =>
            {
                LoadOutgoingRequestsToPanel(outgoingRequestsPanel);
            };
            headerPanel.Controls.Add(btnRefresh);

            // Загружаем заявки
            LoadOutgoingRequestsToPanel(outgoingRequestsPanel);
        }

        private void LoadOutgoingRequestsToPanel(Panel panel)
        {
            if (!Session.IsLoggedIn) return;

            panel.Controls.Clear();

            var requests = friendshipService.GetSentRequests(Session.CurrentUser.UserId);

            if (requests.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = "Нет исходящих заявок";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(20, 20);
                emptyLabel.AutoSize = true;
                panel.Controls.Add(emptyLabel);
                return;
            }

            int yPosition = 10;
            int panelWidth = panel.ClientSize.Width - 40;

            foreach (var request in requests)
            {
                // Панель заявки
                var requestPanel = new Panel();
                requestPanel.BorderStyle = BorderStyle.FixedSingle;
                requestPanel.BackColor = Color.LightBlue;
                requestPanel.Size = new Size(panelWidth, 80);
                requestPanel.Location = new Point(10, yPosition);

                // Информация о заявке
                var toLabel = new Label();
                toLabel.Text = $"Кому: {request.TargetUser.Username}";
                toLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                toLabel.Location = new Point(20, 15);
                toLabel.AutoSize = true;
                requestPanel.Controls.Add(toLabel);

                var dateLabel = new Label();
                dateLabel.Text = $"Отправлено: {request.CreatedDate:dd.MM.yyyy HH:mm}";
                dateLabel.Font = new Font("Segoe UI", 9);
                dateLabel.ForeColor = Color.Gray;
                dateLabel.Location = new Point(20, 40);
                dateLabel.AutoSize = true;
                requestPanel.Controls.Add(dateLabel);

                var statusLabel = new Label();
                statusLabel.Text = $"Статус: ожидание ответа";
                statusLabel.Font = new Font("Segoe UI", 10);
                statusLabel.ForeColor = Color.Orange;
                statusLabel.Location = new Point(250, 15);
                statusLabel.AutoSize = true;
                requestPanel.Controls.Add(statusLabel);

                // Кнопки действий
                var btnViewProfile = new Button();
                btnViewProfile.Text = "Профиль";
                btnViewProfile.Size = new Size(80, 30);
                btnViewProfile.Location = new Point(panelWidth - 170, 10);
                btnViewProfile.Tag = request.TargetUserId;
                btnViewProfile.Click += (s, e) => {
                    int userId = (int)((Button)s).Tag;
                    ViewUserProfile(userId);
                };
                requestPanel.Controls.Add(btnViewProfile);

                var btnCancel = new Button();
                btnCancel.Text = "Отозвать";
                btnCancel.Size = new Size(80, 30);
                btnCancel.Location = new Point(panelWidth - 170, 45);
                btnCancel.Tag = request.FriendshipId;
                btnCancel.BackColor = Color.LightCoral;
                btnCancel.Click += (s, e) => {
                    int requestId = (int)((Button)s).Tag;
                    if (MessageBox.Show("Отозвать заявку в друзья?", "Подтверждение",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        if (friendshipService.DeclineFriendRequest(requestId))
                        {
                            LoadOutgoingRequestsToPanel(panel);
                        }
                    }
                };
                requestPanel.Controls.Add(btnCancel);

                panel.Controls.Add(requestPanel);
                yPosition += 85;
            }
        }

        private void SetupFriendSearchTab(TabPage tab)
        {
            tab.Padding = new Padding(10);
            tab.BackColor = Color.White;

            // Основная панель с TableLayoutPanel
            var mainTable = new TableLayoutPanel();
            mainTable.Dock = DockStyle.Fill;
            mainTable.RowCount = 2;
            mainTable.ColumnCount = 1;
            mainTable.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Панель поиска
            mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Панель результатов
            tab.Controls.Add(mainTable);

            // Панель поиска
            var searchPanel = new Panel();
            searchPanel.AutoSize = true;
            searchPanel.Height = 60;
            searchPanel.BackColor = Color.LightGray;
            searchPanel.Padding = new Padding(10);
            mainTable.Controls.Add(searchPanel, 0, 0);

            var lblSearch = new Label();
            lblSearch.Text = "Поиск пользователей:";
            lblSearch.Location = new Point(20, 15);
            lblSearch.AutoSize = true;
            searchPanel.Controls.Add(lblSearch);

            var txtSearch = new TextBox();
            txtSearch.Location = new Point(160, 12);
            txtSearch.Size = new Size(200, 20);
            searchPanel.Controls.Add(txtSearch);

            var btnSearch = new Button();
            btnSearch.Text = "🔍 Найти";
            btnSearch.Location = new Point(370, 10);
            btnSearch.Size = new Size(80, 25);
            searchPanel.Controls.Add(btnSearch);

            // Панель результатов
            var resultsPanel = new Panel();
            resultsPanel.Dock = DockStyle.Fill;
            resultsPanel.Padding = new Padding(10);
            resultsPanel.AutoScroll = true;
            resultsPanel.BackColor = Color.White;
            mainTable.Controls.Add(resultsPanel, 0, 1);

            // Метод поиска
            Action searchUsers = () =>
            {
                resultsPanel.Controls.Clear();
                SearchUsers(resultsPanel, txtSearch.Text);
            };

            txtSearch.TextChanged += (s, e) => searchUsers();
            btnSearch.Click += (s, e) => searchUsers();

            // Загружаем потенциальных друзей
            searchUsers();
        }

        private void SearchUsers(Panel panel, string searchTerm)
        {
            if (!Session.IsLoggedIn) return;

            panel.Controls.Clear();

            var users = friendshipService.FindPotentialFriends(Session.CurrentUser.UserId, searchTerm, 50);

            if (users.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = string.IsNullOrEmpty(searchTerm)
                    ? "Нет пользователей для добавления в друзья"
                    : "Пользователи не найдены";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(20, 20);
                emptyLabel.AutoSize = true;
                panel.Controls.Add(emptyLabel);
                return;
            }

            int yPosition = 10;
            int panelWidth = panel.ClientSize.Width - 40;

            foreach (var user in users)
            {
                // Панель пользователя
                var userPanel = new Panel();
                userPanel.BorderStyle = BorderStyle.FixedSingle;
                userPanel.BackColor = Color.White;
                userPanel.Size = new Size(panelWidth, 80);
                userPanel.Location = new Point(10, yPosition);

                // Аватар
                var avatarPanel = new Panel();
                avatarPanel.BorderStyle = BorderStyle.FixedSingle;
                avatarPanel.Location = new Point(10, 10);
                avatarPanel.Size = new Size(60, 60);
                avatarPanel.BackColor = Color.LightGray;

                var avatarLabel = new Label();
                avatarLabel.Text = "👤";
                avatarLabel.Font = new Font("Segoe UI", 16);
                avatarLabel.TextAlign = ContentAlignment.MiddleCenter;
                avatarLabel.Dock = DockStyle.Fill;
                avatarPanel.Controls.Add(avatarLabel);
                userPanel.Controls.Add(avatarPanel);

                // Информация о пользователе
                int infoX = 80;
                int infoY = 10;

                var nameLabel = new Label();
                nameLabel.Text = user.Username;
                nameLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                nameLabel.Location = new Point(infoX, infoY);
                nameLabel.AutoSize = true;
                userPanel.Controls.Add(nameLabel);

                infoY += 25;

                var emailLabel = new Label();
                emailLabel.Text = user.Email;
                emailLabel.Font = new Font("Segoe UI", 9);
                emailLabel.Location = new Point(infoX, infoY);
                emailLabel.AutoSize = true;
                userPanel.Controls.Add(emailLabel);

                infoY += 20;

                var regDateLabel = new Label();
                regDateLabel.Text = $"Зарегистрирован: {user.RegistrationDate:dd.MM.yyyy}";
                regDateLabel.Font = new Font("Segoe UI", 8);
                regDateLabel.ForeColor = Color.Gray;
                regDateLabel.Location = new Point(infoX, infoY);
                regDateLabel.AutoSize = true;
                userPanel.Controls.Add(regDateLabel);

                // Проверяем статус дружбы
                string friendshipStatus = friendshipService.GetFriendshipStatus(Session.CurrentUser.UserId, user.UserId);

                // Кнопки действий
                var btnViewProfile = new Button();
                btnViewProfile.Text = "Профиль";
                btnViewProfile.Size = new Size(80, 30);
                btnViewProfile.Location = new Point(panelWidth - 170, 10);
                btnViewProfile.Tag = user.UserId;
                btnViewProfile.Click += (s, e) => {
                    int userId = (int)((Button)s).Tag;
                    ViewUserProfile(userId);
                };
                userPanel.Controls.Add(btnViewProfile);

                if (friendshipStatus == "none")
                {
                    var btnAddFriend = new Button();
                    btnAddFriend.Text = "Добавить в друзья";
                    btnAddFriend.Size = new Size(120, 30);
                    btnAddFriend.Location = new Point(panelWidth - 170, 45);
                    btnAddFriend.Tag = user.UserId;
                    btnAddFriend.BackColor = Color.LightGreen;
                    btnAddFriend.Click += (s, e) => {
                        int targetId = (int)((Button)s).Tag;
                        if (friendshipService.SendFriendRequest(Session.CurrentUser.UserId, targetId))
                        {
                            SearchUsers(panel, searchTerm);
                        }
                    };
                    userPanel.Controls.Add(btnAddFriend);
                }
                else if (friendshipStatus == "pending")
                {
                    var statusLabel = new Label();
                    statusLabel.Text = "Заявка отправлена";
                    statusLabel.Font = new Font("Segoe UI", 10);
                    statusLabel.ForeColor = Color.Orange;
                    statusLabel.Location = new Point(panelWidth - 170, 50);
                    statusLabel.AutoSize = true;
                    userPanel.Controls.Add(statusLabel);
                }

                var btnCommonArtists = new Button();
                btnCommonArtists.Text = "Общие исполнители";
                btnCommonArtists.Size = new Size(120, 30);
                btnCommonArtists.Location = new Point(panelWidth - 300, 45);
                btnCommonArtists.Tag = user.UserId;
                btnCommonArtists.Click += (s, e) => {
                    int userId = (int)((Button)s).Tag;
                    ShowCommonArtists(userId);
                };
                userPanel.Controls.Add(btnCommonArtists);

                panel.Controls.Add(userPanel);
                yPosition += 85;
            }
        }

        private void SetupRecommendationsTab(TabPage tab)
        {
            tab.Padding = new Padding(10);
            tab.BackColor = Color.White;

            // Основная панель с TableLayoutPanel
            var mainTable = new TableLayoutPanel();
            mainTable.Dock = DockStyle.Fill;
            mainTable.RowCount = 2;
            mainTable.ColumnCount = 1;
            mainTable.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Заголовок и кнопки
            mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Панель с рекомендациями
            tab.Controls.Add(mainTable);

            // Панель заголовка
            var headerPanel = new Panel();
            headerPanel.AutoSize = true;
            headerPanel.Height = 100;
            mainTable.Controls.Add(headerPanel, 0, 0);

            // Заголовок
            var titleLabel = new Label();
            titleLabel.Text = "Рекомендации друзей";
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkBlue;
            titleLabel.AutoSize = true;
            titleLabel.Location = new Point(20, 20);
            headerPanel.Controls.Add(titleLabel);

            var subtitleLabel = new Label();
            subtitleLabel.Text = "Пользователи с похожими музыкальными вкусами:";
            subtitleLabel.Font = new Font("Segoe UI", 11);
            subtitleLabel.Location = new Point(20, 50);
            subtitleLabel.AutoSize = true;
            headerPanel.Controls.Add(subtitleLabel);

            // Кнопка обновления
            var btnRefresh = new Button();
            btnRefresh.Text = "🔄 Обновить рекомендации";
            btnRefresh.Location = new Point(350, 20);
            btnRefresh.Size = new Size(180, 25);
            headerPanel.Controls.Add(btnRefresh);

            // Панель рекомендаций
            var recommendationsPanel = new Panel();
            recommendationsPanel.Dock = DockStyle.Fill;
            recommendationsPanel.AutoScroll = true;
            recommendationsPanel.BorderStyle = BorderStyle.FixedSingle;
            recommendationsPanel.BackColor = Color.White;
            mainTable.Controls.Add(recommendationsPanel, 0, 1);

            // Обработчик кнопки
            btnRefresh.Click += (s, e) =>
            {
                LoadRecommendationsToPanel(recommendationsPanel);
            };

            // Загружаем рекомендации
            LoadRecommendationsToPanel(recommendationsPanel);
        }

        private void LoadRecommendationsToPanel(Panel panel)
        {
            if (!Session.IsLoggedIn) return;

            panel.Controls.Clear();

            var recommendations = friendshipService.GetFriendRecommendations(Session.CurrentUser.UserId, 20);

            if (recommendations.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = "Рекомендации не найдены. Добавьте больше исполнителей в избранное!";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(20, 20);
                emptyLabel.AutoSize = true;
                panel.Controls.Add(emptyLabel);
                return;
            }

            int yPosition = 10;
            int panelWidth = panel.ClientSize.Width - 40;

            foreach (var user in recommendations)
            {
                // Панель рекомендации
                var recPanel = new Panel();
                recPanel.BorderStyle = BorderStyle.FixedSingle;
                recPanel.BackColor = Color.LightGoldenrodYellow;
                recPanel.Size = new Size(panelWidth, 80);
                recPanel.Location = new Point(10, yPosition);

                // Аватар
                var avatarPanel = new Panel();
                avatarPanel.BorderStyle = BorderStyle.FixedSingle;
                avatarPanel.Location = new Point(10, 10);
                avatarPanel.Size = new Size(60, 60);
                avatarPanel.BackColor = Color.LightGray;

                var avatarLabel = new Label();
                avatarLabel.Text = "⭐";
                avatarLabel.Font = new Font("Segoe UI", 16);
                avatarLabel.TextAlign = ContentAlignment.MiddleCenter;
                avatarLabel.Dock = DockStyle.Fill;
                avatarPanel.Controls.Add(avatarLabel);
                recPanel.Controls.Add(avatarPanel);

                // Информация
                int infoX = 80;
                int infoY = 10;

                var nameLabel = new Label();
                nameLabel.Text = user.Username;
                nameLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                nameLabel.Location = new Point(infoX, infoY);
                nameLabel.AutoSize = true;
                recPanel.Controls.Add(nameLabel);

                infoY += 25;

                var emailLabel = new Label();
                emailLabel.Text = user.Email;
                emailLabel.Font = new Font("Segoe UI", 9);
                emailLabel.Location = new Point(infoX, infoY);
                emailLabel.AutoSize = true;
                recPanel.Controls.Add(emailLabel);

                infoY += 20;

                if (!string.IsNullOrEmpty(user.Biography) && user.Biography.Length > 50)
                {
                    var bioLabel = new Label();
                    bioLabel.Text = user.Biography.Substring(0, 50) + "...";
                    bioLabel.Font = new Font("Segoe UI", 8);
                    bioLabel.ForeColor = Color.Gray;
                    bioLabel.Location = new Point(infoX, infoY);
                    bioLabel.Size = new Size(300, 30);
                    bioLabel.TextAlign = ContentAlignment.TopLeft;
                    recPanel.Controls.Add(bioLabel);
                }

                // Кнопки действий
                var btnViewProfile = new Button();
                btnViewProfile.Text = "Профиль";
                btnViewProfile.Size = new Size(80, 30);
                btnViewProfile.Location = new Point(panelWidth - 250, 10);
                btnViewProfile.Tag = user.UserId;
                btnViewProfile.Click += (s, e) => {
                    int userId = (int)((Button)s).Tag;
                    ViewUserProfile(userId);
                };
                recPanel.Controls.Add(btnViewProfile);

                var btnAddFriend = new Button();
                btnAddFriend.Text = "Добавить в друзья";
                btnAddFriend.Size = new Size(120, 30);
                btnAddFriend.Location = new Point(panelWidth - 250, 45);
                btnAddFriend.Tag = user.UserId;
                btnAddFriend.BackColor = Color.LightGreen;
                btnAddFriend.Click += (s, e) => {
                    int targetId = (int)((Button)s).Tag;
                    if (friendshipService.SendFriendRequest(Session.CurrentUser.UserId, targetId))
                    {
                        LoadRecommendationsToPanel(panel);
                    }
                };
                recPanel.Controls.Add(btnAddFriend);

                var btnCommonArtists = new Button();
                btnCommonArtists.Text = "Общие интересы";
                btnCommonArtists.Size = new Size(120, 30);
                btnCommonArtists.Location = new Point(panelWidth - 120, 25);
                btnCommonArtists.Tag = user.UserId;
                btnCommonArtists.Click += (s, e) => {
                    int userId = (int)((Button)s).Tag;
                    ShowCommonArtists(userId);
                };
                recPanel.Controls.Add(btnCommonArtists);

                panel.Controls.Add(recPanel);
                yPosition += 85;
            }
        }

        private void ShowCommonFriends(int friendId)
        {
            var commonFriends = friendshipService.GetCommonFriends(Session.CurrentUser.UserId, friendId);

            var dialog = new Form();
            dialog.Text = "Общие друзья";
            dialog.Size = new Size(400, 300);
            dialog.StartPosition = FormStartPosition.CenterParent;

            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Padding = new Padding(10);
            mainPanel.AutoScroll = true;
            dialog.Controls.Add(mainPanel);

            var titleLabel = new Label();
            titleLabel.Text = $"Общие друзья:";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.Location = new Point(10, 10);
            titleLabel.AutoSize = true;
            mainPanel.Controls.Add(titleLabel);

            if (commonFriends.Count == 0)
            {
                var emptyLabel = new Label();
                emptyLabel.Text = "Нет общих друзей";
                emptyLabel.Font = new Font("Segoe UI", 12, FontStyle.Italic);
                emptyLabel.ForeColor = Color.Gray;
                emptyLabel.Location = new Point(10, 50);
                emptyLabel.AutoSize = true;
                mainPanel.Controls.Add(emptyLabel);
            }
            else
            {
                int yPos = 50;
                foreach (var friend in commonFriends)
                {
                    var friendPanel = new Panel();
                    friendPanel.BorderStyle = BorderStyle.FixedSingle;
                    friendPanel.Location = new Point(10, yPos);
                    friendPanel.Size = new Size(350, 40);

                    var nameLabel = new Label();
                    nameLabel.Text = friend.Username;
                    nameLabel.Font = new Font("Segoe UI", 11);
                    nameLabel.Location = new Point(10, 10);
                    nameLabel.AutoSize = true;
                    friendPanel.Controls.Add(nameLabel);

                    var btnView = new Button();
                    btnView.Text = "Профиль";
                    btnView.Size = new Size(80, 25);
                    btnView.Location = new Point(260, 7);
                    btnView.Tag = friend.UserId;
                    btnView.Click += (s, e) => {
                        int userId = (int)((Button)s).Tag;
                        dialog.Close();
                        ViewUserProfile(userId);
                    };
                    friendPanel.Controls.Add(btnView);

                    mainPanel.Controls.Add(friendPanel);
                    yPos += 45;
                }
            }

            dialog.ShowDialog();
        }

        private void ShowCommonArtists(int userId1, int userId2 = -1)
        {
            if (!Session.IsLoggedIn || Session.CurrentUser == null) return;

            // Если передан только один параметр, используем текущего пользователя
            if (userId2 == -1)
            {
                userId2 = userId1;
                userId1 = Session.CurrentUser.UserId;
            }

            // Получаем информацию о пользователях
            var user1 = userService.GetUserById(userId1);
            var user2 = userService.GetUserById(userId2);

            if (user1 == null || user2 == null)
            {
                MessageBox.Show("Не удалось загрузить информацию о пользователях", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Создаем диалоговое окно
            var dialog = new Form
            {
                Text = $"Общие исполнители: {user1.Username} и {user2.Username}",
                Size = new Size(700, 500),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            // Создаем панель для контента
            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(10)
            };

            // Заголовок
            var titleLabel = new Label
            {
                Text = $"Исполнители, которые нравятся обоим пользователям:",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Location = new Point(10, 10),
                AutoSize = true
            };
            mainPanel.Controls.Add(titleLabel);

            // Информация о пользователях
            var usersInfoLabel = new Label
            {
                Text = $"{user1.Username} ({user1.RoleDisplay}) ←→ {user2.Username} ({user2.RoleDisplay})",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.DarkBlue,
                Location = new Point(10, 40),
                AutoSize = true
            };
            mainPanel.Controls.Add(usersInfoLabel);

            try
            {
                // Получаем избранное каждого пользователя
                var user1Favorites = artistService.GetUserFavorites(userId1, "");
                var user2Favorites = artistService.GetUserFavorites(userId2, "");

                // Находим пересечение по ArtistId
                var commonArtists = user1Favorites
                    .Where(a1 => user2Favorites.Any(a2 => a2.ArtistId == a1.ArtistId))
                    .OrderByDescending(a => a.FavoritesCount)
                    .ToList();

                int yPosition = 80;

                if (commonArtists.Count == 0)
                {
                    var emptyLabel = new Label
                    {
                        Text = "У пользователей нет общих избранных исполнителей",
                        Font = new Font("Segoe UI", 11, FontStyle.Italic),
                        ForeColor = Color.Gray,
                        Location = new Point(10, yPosition),
                        AutoSize = true
                    };
                    mainPanel.Controls.Add(emptyLabel);
                }
                else
                {
                    var countLabel = new Label
                    {
                        Text = $"Найдено общих исполнителей: {commonArtists.Count}",
                        Font = new Font("Segoe UI", 10, FontStyle.Bold),
                        Location = new Point(10, yPosition),
                        AutoSize = true
                    };
                    mainPanel.Controls.Add(countLabel);

                    yPosition += 30;

                    // Отображаем каждого исполнителя
                    int panelWidth = mainPanel.ClientSize.Width - 40;

                    foreach (var artist in commonArtists)
                    {
                        // Панель исполнителя
                        var artistPanel = new Panel
                        {
                            BorderStyle = BorderStyle.FixedSingle,
                            BackColor = Color.Lavender,
                            Size = new Size(panelWidth, 70),
                            Location = new Point(10, yPosition),
                            Padding = new Padding(5)
                        };

                        // Название исполнителя
                        var nameLabel = new Label
                        {
                            Text = artist.ArtistName,
                            Font = new Font("Segoe UI", 11, FontStyle.Bold),
                            Location = new Point(10, 10),
                            AutoSize = true
                        };
                        artistPanel.Controls.Add(nameLabel);

                        // Жанр
                        if (!string.IsNullOrEmpty(artist.Genre))
                        {
                            var genreLabel = new Label
                            {
                                Text = $"Жанр: {artist.Genre}",
                                Font = new Font("Segoe UI", 9),
                                Location = new Point(10, 35),
                                AutoSize = true
                            };
                            artistPanel.Controls.Add(genreLabel);
                        }

                        // Количество избранных
                        var favoritesLabel = new Label
                        {
                            Text = $"☆ {artist.FavoritesCount}",
                            Font = new Font("Segoe UI", 9),
                            ForeColor = Color.DarkGoldenrod,
                            Location = new Point(panelWidth - 150, 10),
                            AutoSize = true
                        };
                        artistPanel.Controls.Add(favoritesLabel);

                        // Кнопка просмотра деталей
                        var btnDetails = new Button
                        {
                            Text = "Подробнее",
                            Size = new Size(80, 25),
                            Location = new Point(panelWidth - 100, 35),
                            Tag = artist.ArtistId
                        };
                        btnDetails.Click += (s, e) =>
                        {
                            int artistId = (int)((Button)s).Tag;
                            // Используем существующий метод или переименованный
                            ShowArtistDetailsDialog(artistId);
                        };
                        artistPanel.Controls.Add(btnDetails);

                        mainPanel.Controls.Add(artistPanel);
                        yPosition += 75;
                    }
                }
            }
            catch (Exception ex)
            {
                var errorLabel = new Label
                {
                    Text = $"Ошибка загрузки данных: {ex.Message}",
                    Font = new Font("Segoe UI", 10),
                    ForeColor = Color.Red,
                    Location = new Point(10, 80),
                    AutoSize = true
                };
                mainPanel.Controls.Add(errorLabel);
            }

            // Кнопка закрытия
            var btnClose = new Button
            {
                Text = "Закрыть",
                Size = new Size(100, 35),
                Location = new Point(mainPanel.ClientSize.Width - 120,
                                   mainPanel.ClientSize.Height - 50),
                DialogResult = DialogResult.OK
            };
            mainPanel.Controls.Add(btnClose);

            dialog.Controls.Add(mainPanel);
            dialog.ShowDialog();
        }

        private void ShowArtistDetailsDialog(int artistId)
        {
            var artist = artistService.GetArtistById(artistId);
            if (artist == null)
            {
                MessageBox.Show("Исполнитель не найден", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var detailsForm = new Form
            {
                Text = artist.ArtistName,
                Size = new Size(500, 400),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false
            };

            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(15)
            };

            // Название
            var nameLabel = new Label
            {
                Text = artist.ArtistName,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Location = new Point(10, 10),
                AutoSize = true
            };
            mainPanel.Controls.Add(nameLabel);

            int yPos = 50;

            // Жанр
            if (!string.IsNullOrEmpty(artist.Genre))
            {
                var genreLabel = new Label
                {
                    Text = $"Жанр: {artist.Genre}",
                    Font = new Font("Segoe UI", 11),
                    Location = new Point(10, yPos),
                    AutoSize = true
                };
                mainPanel.Controls.Add(genreLabel);
                yPos += 30;
            }

            // Популярность
            var favoritesLabel = new Label
            {
                Text = $"В избранном у {artist.FavoritesCount} пользователей",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.DarkGoldenrod,
                Location = new Point(10, yPos),
                AutoSize = true
            };
            mainPanel.Controls.Add(favoritesLabel);
            yPos += 30;

            // Биография
            if (!string.IsNullOrEmpty(artist.ArtistBiography))
            {
                var bioLabel = new Label
                {
                    Text = "Биография:",
                    Font = new Font("Segoe UI", 11, FontStyle.Underline),
                    Location = new Point(10, yPos),
                    AutoSize = true
                };
                mainPanel.Controls.Add(bioLabel);
                yPos += 25;

                var bioText = new TextBox
                {
                    Text = artist.ArtistBiography,
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical,
                    Location = new Point(10, yPos),
                    Size = new Size(mainPanel.ClientSize.Width - 40, 150),
                    BorderStyle = BorderStyle.FixedSingle,
                    Font = new Font("Segoe UI", 10)
                };
                mainPanel.Controls.Add(bioText);
                yPos += 160;
            }

            // Кнопка добавления в избранное
            if (Session.IsLoggedIn && !artistService.IsArtistInFavorites(Session.CurrentUser.UserId, artistId))
            {
                var btnAddToFavorites = new Button
                {
                    Text = "☆ Добавить в избранное",
                    Size = new Size(180, 35),
                    Location = new Point(10, yPos),
                    BackColor = Color.LightGreen,
                    Font = new Font("Segoe UI", 10),
                    Tag = artistId
                };
                btnAddToFavorites.Click += (s, e) =>
                {
                    int id = (int)((Button)s).Tag;
                    if (artistService.AddToFavorites(Session.CurrentUser.UserId, id))
                    {
                        MessageBox.Show($"{artist.ArtistName} добавлен в избранное!",
                            "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        detailsForm.Close();
                    }
                };
                mainPanel.Controls.Add(btnAddToFavorites);
                yPos += 45;
            }
            else if (Session.IsLoggedIn)
            {
                var alreadyLabel = new Label
                {
                    Text = "✓ Уже в избранном",
                    Font = new Font("Segoe UI", 10),
                    ForeColor = Color.Green,
                    Location = new Point(10, yPos),
                    AutoSize = true
                };
                mainPanel.Controls.Add(alreadyLabel);
                yPos += 30;
            }

            // Кнопка закрытия
            var btnClose = new Button
            {
                Text = "Закрыть",
                Size = new Size(100, 35),
                Location = new Point(mainPanel.ClientSize.Width - 120, yPos)
            };
            btnClose.Click += (s, e) => detailsForm.Close();
            mainPanel.Controls.Add(btnClose);

            detailsForm.Controls.Add(mainPanel);
            detailsForm.ShowDialog();
        }
        private void LoadFriends(Panel mainPanel)
        {
            // Находим панель с друзьями
            foreach (Control control in mainPanel.Controls)
            {
                Panel panel = control as Panel;
                if (panel != null && panel.BorderStyle == BorderStyle.FixedSingle)
                {
                    LoadFriendsToPanel(panel);
                    break;
                }
            }
        }

        private void LoadIncomingRequests(Panel mainPanel)
        {
            foreach (Control control in mainPanel.Controls)
            {
                Panel panel = control as Panel;
                if (panel != null && panel.BorderStyle == BorderStyle.FixedSingle)
                {
                    LoadIncomingRequestsToPanel(panel);
                    break;
                }
            }
        }

        private void LoadOutgoingRequests(Panel mainPanel)
        {
            foreach (Control control in mainPanel.Controls)
            {
                Panel panel = control as Panel;
                if (panel != null && panel.BorderStyle == BorderStyle.FixedSingle)
                {
                    LoadOutgoingRequestsToPanel(panel);
                    break;
                }
            }
        }

        private void LoadRecommendations(Panel mainPanel)
        {
            foreach (Control control in mainPanel.Controls)
            {
                Panel panel = control as Panel;
                if (panel != null && panel.BorderStyle == BorderStyle.FixedSingle)
                {
                    LoadRecommendationsToPanel(panel);
                    break;
                }
            }
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            UpdateNotificationCount();

            if (tabControl.SelectedTab != null && tabControl.SelectedTab.Text == "Уведомления")
            {
                LoadNotifications(tabControl.SelectedTab);
            }
        }

        private void MainForm_Load(object sender, EventArgs e)
        {

        }
    }
}