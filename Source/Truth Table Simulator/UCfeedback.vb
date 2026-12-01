


Public Class UCfeedback

    Dim rating As Integer

    Public Sub New()
        InitializeComponent()
        TxtLabel2.Text = "Feedback is saved on this computer. To contact us, use the email link below."
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick

    End Sub

    Private Sub Label3_Click(sender As Object, e As EventArgs) Handles TxtLabel2.Click

    End Sub

    Private Sub LinkLabel1_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles LinkLabel1.LinkClicked
        ' Set LinkLabel properties
        LinkLabel1.Text = "truthtablesimulator2024@gmail.com" ' Replace with your email address
        LinkLabel1.LinkVisited = True ' Set link underline style (optional)
    End Sub

    Private Sub EmailAddressLinkLabel_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles LinkLabel1.LinkClicked
        ' Launch default email client to compose a new email
        Dim mailtoLink As String = $"mailto:{LinkLabel1.Text}"
        Process.Start(mailtoLink)
    End Sub


    Private Sub pb_wstar5_Click(sender As Object, e As EventArgs)
    End Sub

    Private Sub PictureBox4_Click(sender As Object, e As EventArgs) Handles pb_wstar5.Click
        pb_wstar1.Image = My.Resources.yellowstar
        pb_wstar2.Image = My.Resources.yellowstar
        pb_wstar3.Image = My.Resources.yellowstar
        pb_wstar4.Image = My.Resources.yellowstar
        pb_wstar5.Image = My.Resources.yellowstar
        rating = 5
    End Sub

    Private Sub pb_wstar4_Click(sender As Object, e As EventArgs) Handles pb_wstar4.Click
        pb_wstar1.Image = My.Resources.yellowstar
        pb_wstar2.Image = My.Resources.yellowstar
        pb_wstar3.Image = My.Resources.yellowstar
        pb_wstar4.Image = My.Resources.yellowstar
        pb_wstar5.Image = My.Resources.white_star
        rating = 4
    End Sub

    Private Sub pb_wstar3_Click(sender As Object, e As EventArgs) Handles pb_wstar3.Click
        pb_wstar1.Image = My.Resources.yellowstar
        pb_wstar2.Image = My.Resources.yellowstar
        pb_wstar3.Image = My.Resources.yellowstar
        pb_wstar4.Image = My.Resources.white_star
        pb_wstar5.Image = My.Resources.white_star
        rating = 3
    End Sub

    Private Sub pb_wstar2_Click(sender As Object, e As EventArgs) Handles pb_wstar2.Click
        pb_wstar1.Image = My.Resources.yellowstar
        pb_wstar2.Image = My.Resources.yellowstar
        pb_wstar3.Image = My.Resources.white_star
        pb_wstar4.Image = My.Resources.white_star
        pb_wstar5.Image = My.Resources.white_star
        rating = 2
    End Sub

    Private Sub pb_wstar1_Click(sender As Object, e As EventArgs) Handles pb_wstar1.Click
        pb_wstar1.Image = My.Resources.yellowstar
        pb_wstar2.Image = My.Resources.white_star
        pb_wstar3.Image = My.Resources.white_star
        pb_wstar4.Image = My.Resources.white_star
        pb_wstar5.Image = My.Resources.white_star
        rating = 1
    End Sub

    Private Sub Label10_Click(sender As Object, e As EventArgs) Handles StarLabel1.Click

    End Sub

    Private Sub StarLabel4_Click(sender As Object, e As EventArgs) Handles StarLabel4.Click

    End Sub

    Private Sub TxtLabel1_Click(sender As Object, e As EventArgs) Handles TxtLabel1.Click

    End Sub

    Private Sub SubmitBtn_Click(sender As Object, e As EventArgs) Handles SubmitBtn.Click
        If rating < 1 OrElse rating > 5 Then
            MessageBox.Show("Select a rating from 1 to 5 first.", "Feedback", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        If MessageBox.Show("Save this feedback on this computer?", "Save Feedback", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Try
            Dim store As New LocalDataStore()
            store.SaveFeedback(rating, tb_acceptsuggestion.Text)
            ResetFeedback()
            MessageBox.Show("Thank you! Your feedback was saved on this computer.", "Feedback Saved", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            MessageBox.Show("Could not save your feedback: " & ex.Message, "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub ResetFeedback()
        rating = 0
        pb_wstar1.Image = My.Resources.white_star
        pb_wstar2.Image = My.Resources.white_star
        pb_wstar3.Image = My.Resources.white_star
        pb_wstar4.Image = My.Resources.white_star
        pb_wstar5.Image = My.Resources.white_star
        tb_acceptsuggestion.Clear()
    End Sub

    Private Sub StarLabelTxt_Click(sender As Object, e As EventArgs) Handles StarLabelTxt.Click

    End Sub

    Private Sub StarLabel2_Click(sender As Object, e As EventArgs) Handles StarLabel2.Click

    End Sub

    Private Sub StarLabel3_Click(sender As Object, e As EventArgs) Handles StarLabel3.Click

    End Sub

    Private Sub StarLabel5_Click(sender As Object, e As EventArgs) Handles StarLabel5.Click

    End Sub

    Private Sub CommentBoxLabel_Click(sender As Object, e As EventArgs) Handles CommentBoxLabel.Click

    End Sub

    Private Sub tb_acceptsuggestion_TextChanged(sender As Object, e As EventArgs) Handles tb_acceptsuggestion.TextChanged

    End Sub

    Private Sub CnclBtn_Click(sender As Object, e As EventArgs) Handles CnclBtn.Click
        Dim result As DialogResult = MessageBox.Show("Are you sure you want to cancel your feedback? All entered information will be lost.", "Cancel Feedback", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        If result = DialogResult.Yes Then
            ResetFeedback()
            Console.WriteLine("Feedback cancelled.")
        Else
            Console.WriteLine("Feedback submission continued.")
        End If
    End Sub

    Private Sub TxtLabel3_Click(sender As Object, e As EventArgs) Handles TxtLabel3.Click

    End Sub

    Private Sub Panel3_Paint(sender As Object, e As PaintEventArgs) Handles Panel3.Paint

    End Sub

    Private Sub UCfeedback_Load(sender As Object, e As EventArgs)

    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        tb_acceptsuggestion.Clear()

    End Sub

    Private Sub FbTitle_Click(sender As Object, e As EventArgs) Handles FbTitle.Click

    End Sub
End Class
