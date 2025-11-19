using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using TaskPlannerPro.Models;
using TaskPlannerPro.Services;
using Microsoft.VisualBasic; 

namespace TaskPlannerPro
{
    public partial class Form1 : Form
    {
        private DatabaseContext _db;
        private AuthService _auth;
        private System.Windows.Forms.Timer _notifyTimer;
        private NotifyIcon _trayIcon;

    
        private readonly Color ClrBackground = Color.FromArgb(30, 30, 35); 
        private readonly Color ClrMenu = Color.FromArgb(40, 40, 50);       
        private readonly Color ClrHeader = Color.FromArgb(50, 50, 70);    
        private readonly Color ClrText = Color.White;                     
        private readonly Color ClrSelection = Color.FromArgb(70, 70, 80);  

        private DataGridView grid;
        private Panel sideMenu;
        private Label lblUser;

        public Form1()
        {
            InitializeComponent();
            _db = new DatabaseContext();
            _auth = new AuthService(_db);
            
            SetupNotifications();
            SetupUI();

            SetupGridColumns();

            this.Load += (s, e) => AuthFlow();
        }

        
        private void SetupNotifications()
        {
            _trayIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Visible = true,
                Text = "Task Planner"
            };

            _notifyTimer = new System.Windows.Forms.Timer { Interval = 60000 }; 
            _notifyTimer.Tick += (s, e) => CheckDeadlines();
            _notifyTimer.Start();
        }

        private void CheckDeadlines()
        {
            if (_auth.CurrentUser == null) return;

            var urgentTasks = _db.Tasks
                .Where(t => t.UserId == _auth.CurrentUser.Id && !t.IsCompleted && t.Deadline > DateTime.Now && t.Deadline < DateTime.Now.AddHours(2))
                .ToList();

            if (urgentTasks.Any())
            {
                _trayIcon.ShowBalloonTip(3000, "Напоминание", $"У вас {urgentTasks.Count} срочных задач!", ToolTipIcon.Info);
            }
        }

        
        private void SetupGridColumns()
        {
            grid.AutoGenerateColumns = false;

            //Название
            var colTitle = new DataGridViewTextBoxColumn();
            colTitle.DataPropertyName = "Title";
            colTitle.HeaderText = "ЗАДАЧА (Дважды кликни для изм.)";
            colTitle.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colTitle.MinimumWidth = 200;
            grid.Columns.Add(colTitle);

            // Срок
            var colDate = new DataGridViewTextBoxColumn();
            colDate.DataPropertyName = "Deadline";
            colDate.HeaderText = "СРОК";
            colDate.Width = 120;
            colDate.DefaultCellStyle.Format = "dd.MM.yyyy";
            colDate.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colDate.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns.Add(colDate);

            // Чекбокс 
            var colCheck = new DataGridViewCheckBoxColumn();
            colCheck.DataPropertyName = "IsCompleted";
            colCheck.HeaderText = "ГОТОВО";
            colCheck.Width = 80;
            colCheck.FalseValue = false;
            colCheck.TrueValue = true;
            grid.Columns.Add(colCheck);
        }

        private void SetupUI()
        {
            this.Text = "Task Planner Pro";
            this.Size = new Size(1000, 650);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = ClrBackground;
            this.ForeColor = ClrText;

            sideMenu = new Panel { Dock = DockStyle.Left, Width = 220, BackColor = ClrMenu };
            Label title = new Label { Text = "PLANNER", Dock = DockStyle.Top, Height = 80, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Color.CornflowerBlue };
            lblUser = new Label { Text = "...", Dock = DockStyle.Bottom, Height = 50, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.Gray };
            sideMenu.Controls.Add(title);
            sideMenu.Controls.Add(lblUser);

            AddBtn("Новая задача", AddTask);
            AddBtn("Сорт: Срок", (s, e) => LoadTasks(true));
            AddBtn("Сорт: Дата", (s, e) => LoadTasks(false));
            AddBtn("Выход", Logout);

            this.Controls.Add(sideMenu);

            Panel content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0), BackColor = ClrBackground };
            this.Controls.Add(content);
            content.BringToFront();

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = ClrBackground,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                RowHeadersVisible = false, 

                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AllowUserToAddRows = false,
                ReadOnly = true 
            };

            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = ClrHeader;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            grid.ColumnHeadersHeight = 45;

 
            grid.DefaultCellStyle.BackColor = ClrBackground;
            grid.DefaultCellStyle.ForeColor = Color.White; 

            grid.DefaultCellStyle.SelectionBackColor = ClrSelection; 
            grid.DefaultCellStyle.SelectionForeColor = Color.White;  

            grid.RowTemplate.Height = 40;


            grid.CellClick += Grid_CellClick;
            grid.CellDoubleClick += Grid_CellDoubleClick;

            content.Controls.Add(grid);
        }


        private void Grid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return; 

            if (e.ColumnIndex == 2)
            {
                var task = (TaskEntity)grid.Rows[e.RowIndex].DataBoundItem;
                task.IsCompleted = !task.IsCompleted;
                _db.SaveChanges();
                grid.InvalidateRow(e.RowIndex); 
            }
        }

        private void Grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var task = (TaskEntity)grid.Rows[e.RowIndex].DataBoundItem;


            string newTitle = Interaction.InputBox("Изменить название:", "Редактирование", task.Title);
            if (string.IsNullOrEmpty(newTitle)) return;

            string newDesc = Interaction.InputBox("Изменить описание:", "Редактирование", task.Description);

            string newDate = Interaction.InputBox("Изменить срок:", "Редактирование", task.Deadline.ToString("yyyy-MM-dd"));
            if (DateTime.TryParse(newDate, out DateTime dt))
            {
                task.Deadline = dt;
            }

            task.Title = newTitle;
            task.Description = newDesc;

            _db.SaveChanges();
            LoadTasks();
        }

        private void LoadTasks(bool sortByDate = false)
        {
            if (_auth.CurrentUser == null) return;
            lblUser.Text = _auth.CurrentUser.Username;

            var query = _db.Tasks.Where(t => t.UserId == _auth.CurrentUser.Id);
            if (sortByDate) query = query.OrderBy(t => t.Deadline);
            else query = query.OrderByDescending(t => t.CreatedAt);

            var list = query.ToList();
            grid.DataSource = new System.ComponentModel.BindingList<TaskEntity>(list);

            foreach (DataGridViewRow row in grid.Rows)
            {
                var t = row.DataBoundItem as TaskEntity;
                if (t == null) continue;

                if (t.IsCompleted)
                {
                    row.DefaultCellStyle.ForeColor = Color.Gray;
                    row.DefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Strikeout);
                }
                else if (t.Deadline < DateTime.Now)
                {
                    row.Cells[1].Style.ForeColor = Color.FromArgb(255, 80, 80); 
                }
            }
        }

        private void AddTask(object s, EventArgs e)
        {
            string title = Interaction.InputBox("Название задачи:", "Новая задача");
            if (string.IsNullOrWhiteSpace(title)) return;

            string desc = Interaction.InputBox("Описание (необязательно):", "Новая задача");

            string dateStr = Interaction.InputBox("Срок (ГГГГ-ММ-ДД):", "Срок", DateTime.Now.AddDays(1).ToString("yyyy-MM-dd"));
            if (!DateTime.TryParse(dateStr, out DateTime date)) date = DateTime.Now.AddDays(1);

            _db.Tasks.Add(new TaskEntity
            {
                UserId = _auth.CurrentUser.Id,
                Title = title,
                Description = desc,
                Deadline = date
            });
            _db.SaveChanges();
            LoadTasks();
        }

        private void AuthFlow()
        {
            if (_auth.TryAutoLogin()) { LoadTasks(); return; }

            this.Hide();
            string mode = Interaction.InputBox("1 - Вход\n2 - Регистрация", "Task Planner", "1");
            string u = Interaction.InputBox("Логин:", "Auth", "admin");
            string p = Interaction.InputBox("Пароль:", "Auth", "");

            bool ok = (mode == "2") ? _auth.Register(u, p) : _auth.Login(u, p);
            if (mode == "2" && ok) _auth.Login(u, p);

            if (ok) { this.Show(); LoadTasks(); }
            else { MessageBox.Show("Ошибка входа!"); Application.Exit(); }
        }

        private void Logout(object s, EventArgs e)
        {
            _auth.Logout();
            Application.Restart();
        }

        private void AddBtn(string text, EventHandler action)
        {
            Button btn = new Button
            {
                Text = "  " + text,
                Dock = DockStyle.Top,
                Height = 60,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 11),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(60, 60, 70);
            btn.Click += action;
            sideMenu.Controls.Add(btn);
            btn.BringToFront();
        }
    }
}