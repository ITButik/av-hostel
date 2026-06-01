using av_hostel.Services;
using av_hostel.Views.Fees;
using av_hostel.Views.FirstLaunch;
using av_hostel.Views.Hostel;
using av_hostel.Views.Students;

namespace av_hostel;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute("studentadmission", typeof(StudentAdmissionPage));
        Routing.RegisterRoute("studentdetail",    typeof(StudentDetailPage));
        Routing.RegisterRoute("admissionslip",    typeof(AdmissionSlipPage));

        Routing.RegisterRoute("feestructureform", typeof(FeeStructureFormPage));
        Routing.RegisterRoute("feecollection",    typeof(FeeCollectionPage));
        Routing.RegisterRoute("feereceipt",       typeof(FeeReceiptPage));

        Routing.RegisterRoute("roomform",         typeof(RoomFormPage));
        Routing.RegisterRoute("allocationform",   typeof(AllocationFormPage));
        Routing.RegisterRoute("firstlaunch",      typeof(FirstLaunchPage));

        _ = LoadSchoolNameAsync();
    }

    private async Task LoadSchoolNameAsync()
    {
        try
        {
            var db     = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
            var school = await db.GetSchoolAsync();
            if (!string.IsNullOrWhiteSpace(school?.Name))
                FlyoutSchoolName.Text = school.Name;
        }
        catch { /* silently keep default text if DB isn't ready yet */ }
    }
}
