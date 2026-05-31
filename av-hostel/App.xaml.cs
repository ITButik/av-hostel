using av_hostel.Services;

namespace av_hostel
{
    public partial class App : Application
    {
        public App(DatabaseService db)
        {
            InitializeComponent();

            MainPage = new AppShell();

            // Pre-warm the database on startup (creates tables + seeds on first run)
            Task.Run(db.InitializeAsync);
        }
    }
}
