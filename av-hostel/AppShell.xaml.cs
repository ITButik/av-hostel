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
    }
}
