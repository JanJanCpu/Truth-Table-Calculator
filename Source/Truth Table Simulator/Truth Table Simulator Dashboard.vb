Public Class Simulator
    Private ReadOnly dataPage As Panel
    Private ReadOnly faqPage As Panel
    Private ReadOnly feedbackPage As Panel

    Public Sub New()
        InitializeComponent()
        AutoSize = False
        StartPosition = FormStartPosition.CenterScreen
        Text = "Truth Table Simulator " & GetType(Simulator).Assembly.GetName().Version.ToString(2)
        ConfigureSidebar()
        dataPage = AddScrollablePage(UCdata1)
        faqPage = AddScrollablePage(UCfaqs1)
        feedbackPage = AddScrollablePage(UCfeedback1)
        UserControlHome1.BringToFront()
    End Sub

    Private Sub ConfigureSidebar()
        Sidenav.SuspendLayout()
        Sidenav.AutoSize = False
        Panel4.AutoSize = False
        Panel4.Height = FeedbackButton.Height + FAQsButton.Height + 12
        Panel4.Visible = True
        Dim top = 0
        For Each button In {FeedbackButton, FAQsButton}
            button.AutoSize = False
            button.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            Panel4.Controls.Add(button)
            button.SetBounds(0, top, Sidenav.ClientSize.Width, button.Height)
            top += button.Height + 6
        Next
        Sidenav.ResumeLayout()
        MinimumSize = New Size(Sidenav.Width + UserControlHome1.MinimumHeaderWidth + Width - ClientSize.Width,
                               MyProjectsbtn.Bottom + Panel4.Height + Height - ClientSize.Height)
    End Sub

    Private Function AddScrollablePage(page As UserControl) As Panel
        Dim viewport As New Panel With {
            .Name = page.Name & "Viewport", .Dock = DockStyle.Fill, .AutoScroll = True, .BackColor = page.BackColor}
        page.Dock = DockStyle.None
        page.Anchor = AnchorStyles.Top Or AnchorStyles.Left
        page.Location = Point.Empty
        viewport.Controls.Add(page)
        Panel1.Controls.Add(viewport)
        Return viewport
    End Function

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Dim area = Screen.FromControl(Me).WorkingArea
        Size = New Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height))
        Location = New Point(Math.Max(area.Left, Math.Min(Left, area.Right - Width)),
                             Math.Max(area.Top, Math.Min(Top, area.Bottom - Height)))
    End Sub

    Private Sub Homebtn_Click(sender As Object, e As EventArgs) Handles Homebtn.Click
        UserControlHome1.BringToFront()
    End Sub

    Private Sub FAQsButton_Click(sender As Object, e As EventArgs) Handles FAQsButton.Click
        faqPage.BringToFront()
    End Sub

    Private Sub Databtn_Click(sender As Object, e As EventArgs) Handles Databtn.Click
        dataPage.BringToFront()
    End Sub

    Private Sub MyProjectsbtn_Click(sender As Object, e As EventArgs) Handles MyProjectsbtn.Click
        UCmyproject1.RefreshProjects()
        UCmyproject1.BringToFront()
    End Sub

    Private Sub OpenSavedProject(fileName As String) Handles UCmyproject1.ProjectSelected
        UserControlHome1.OpenProject(fileName)
        UserControlHome1.BringToFront()
    End Sub

    Private Sub ProjectSaved(sender As Object, e As EventArgs) Handles UserControlHome1.ProjectSaved
        UCmyproject1.RefreshProjects()
    End Sub

    Private Sub FeedbackButton_Click(sender As Object, e As EventArgs) Handles FeedbackButton.Click
        feedbackPage.BringToFront()
    End Sub
End Class
