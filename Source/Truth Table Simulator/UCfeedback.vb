Public Class UCfeedback
    Private rating As Integer
    Private ReadOnly stars As PictureBox()

    Public Sub New()
        InitializeComponent()
        TxtLabel2.Text = "Feedback is saved on this computer. To contact us, use the email link below."
        stars = {pb_wstar1, pb_wstar2, pb_wstar3, pb_wstar4, pb_wstar5}
        Dim ratingLabels = {StarLabel1, StarLabel2, StarLabel3, StarLabel4, StarLabel5}
        For index = 0 To stars.Length - 1
            stars(index).Tag = index + 1
            ratingLabels(index).Tag = index + 1
            stars(index).Cursor = Cursors.Hand
            ratingLabels(index).Cursor = Cursors.Hand
            AddHandler stars(index).Click, AddressOf SelectRating
            AddHandler ratingLabels(index).Click, AddressOf SelectRating
        Next
    End Sub

    Private Sub SelectRating(sender As Object, e As EventArgs)
        SetRating(CInt(DirectCast(sender, Control).Tag))
    End Sub

    Private Sub SetRating(value As Integer)
        rating = value
        Dim selectedStar = My.Resources.yellowstar
        Dim emptyStar = My.Resources.white_star
        For index = 0 To stars.Length - 1
            stars(index).Image = If(index < rating, selectedStar, emptyStar)
        Next
    End Sub

    Private Sub LinkLabel1_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles LinkLabel1.LinkClicked
        Try
            Process.Start(New ProcessStartInfo("mailto:" & LinkLabel1.Text) With {.UseShellExecute = True})
            LinkLabel1.LinkVisited = True
        Catch ex As System.ComponentModel.Win32Exception
            MessageBox.Show("Windows could not open an email app. You can email " & LinkLabel1.Text & " from your usual email app.",
                            "Feedback", MessageBoxButtons.OK, MessageBoxIcon.Information)
        End Try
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
        SetRating(0)
        tb_acceptsuggestion.Clear()
    End Sub

    Private Sub CnclBtn_Click(sender As Object, e As EventArgs) Handles CnclBtn.Click
        If MessageBox.Show("Are you sure you want to cancel your feedback? All entered information will be lost.",
                           "Cancel Feedback", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then ResetFeedback()
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        tb_acceptsuggestion.Clear()
    End Sub
End Class
