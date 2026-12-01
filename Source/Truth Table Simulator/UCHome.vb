Public Class UCHome
    Private ReadOnly store As New LocalDataStore()
    Private ReadOnly projectActions As New FlowLayoutPanel()
    Private projectFileName As String
    Private projectName As String
    Private displayedExpression As String
    Public Event ProjectSaved As EventHandler

    Public Sub New()
        InitializeComponent()
        ConfigureWorkspace()
        dgvTruthTable.VirtualMode = False
        dgvTruthTable.ReadOnly = True
        dgvTruthTable.AllowUserToAddRows = False
        dgvTruthTable.AllowUserToDeleteRows = False
        txtExpression.MaxLength = BoolExpr.MaxExpressionLength
        rbTF.Checked = True
        UpdateOutputFormat()
    End Sub

    Friend ReadOnly Property MinimumHeaderWidth As Integer
        Get
            Return Label1.Right + projectActions.Width + Label1.Margin.Right
        End Get
    End Property

    Private Sub ConfigureWorkspace()
        SuspendLayout()
        Dim workspace As New Panel With {
            .Name = "HomeWorkspace", .BackColor = BackColor,
            .Size = New Size(ClientSize.Width, Math.Max(resultTB.Bottom, GroupBox2.Bottom) - Panel1.Height + 12)}
        Dim fields = Controls.Cast(Of Control)().Where(Function(field) field IsNot Panel1 AndAlso field IsNot Panel4 AndAlso
                                                                       field IsNot btn_save AndAlso field IsNot btn_clearall).ToArray()
        workspace.SuspendLayout()
        For Each field In fields
            Dim position = field.Location
            workspace.Controls.Add(field)
            field.Location = New Point(position.X, position.Y - Panel1.Height)
        Next
        workspace.ResumeLayout()

        Dim viewport As New Panel With {.Name = "HomeViewport", .Dock = DockStyle.Fill, .AutoScroll = True, .BackColor = BackColor}
        viewport.Controls.Add(workspace)
        projectActions.Name = "ProjectActions"
        projectActions.Dock = DockStyle.Right
        projectActions.FlowDirection = FlowDirection.RightToLeft
        projectActions.WrapContents = False
        Dim buttonHeight = Math.Max(btn_save.Height + btn_save.Margin.Vertical, btn_clearall.Height + btn_clearall.Margin.Vertical)
        projectActions.Padding = New Padding(0, Math.Max(0, (Panel1.Height - buttonHeight) \ 2), 18, 0)
        projectActions.Width = btn_save.Width + btn_save.Margin.Horizontal + btn_clearall.Width + btn_clearall.Margin.Horizontal + projectActions.Padding.Horizontal
        btn_save.Anchor = AnchorStyles.Top
        btn_clearall.Anchor = AnchorStyles.Top
        projectActions.Controls.AddRange({btn_save, btn_clearall})
        Panel1.Controls.Add(projectActions)

        Controls.Add(viewport)
        Controls.SetChildIndex(viewport, 0)
        ResumeLayout()
    End Sub

    Private Function OutputFormat() As String
        If rbBinary.Checked Then Return "Binary"
        If rbTF.Checked Then Return "TF"
        If rbBoth.Checked Then Return "Both"
        Return ""
    End Function

    Private Sub UpdateOutputFormat()
        EnterBtn.Enabled = OutputFormat() <> "" AndAlso Not String.IsNullOrWhiteSpace(txtExpression.Text)
        If dgvTruthTable.DataSource IsNot Nothing AndAlso OutputFormat() <> "" Then
            dgvTruthTable.DataSource = TruthTableBuilder.Build(displayedExpression, OutputFormat())
        End If
    End Sub

    Public Sub EnterBtn_Click(sender As Object, e As EventArgs) Handles EnterBtn.Click
        Try
            Dim table = TruthTableBuilder.Build(txtExpression.Text, OutputFormat())
            displayedExpression = txtExpression.Text
            dgvTruthTable.DataSource = table
        Catch ex As ArgumentException
            MessageBox.Show(ex.Message, "Invalid expression", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Catch ex As FormatException
            MessageBox.Show(ex.Message, "Invalid expression", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub ExpressionChanged(sender As Object, e As EventArgs) Handles txtExpression.TextChanged
        EnterBtn.Enabled = OutputFormat() <> "" AndAlso Not String.IsNullOrWhiteSpace(txtExpression.Text)
    End Sub

    Private Sub FormatChanged(sender As Object, e As EventArgs) Handles rbBinary.CheckedChanged, rbTF.CheckedChanged, rbBoth.CheckedChanged
        UpdateOutputFormat()
    End Sub

    Private Sub ClearExpression(sender As Object, e As EventArgs) Handles ClrBtn.Click
        ClearTruthTable()
        txtExpression.Clear()
    End Sub

    Private Sub ClearTruthTable()
        dgvTruthTable.DataSource = Nothing
        displayedExpression = Nothing
    End Sub

    Private Sub AppendSymbol(sender As Object, e As EventArgs) Handles btnVariableA.Click, btnVariableB.Click, btnVariableC.Click, btnVariableD.Click, btnNot.Click, btnAnd.Click, btnOr.Click, btnImplication.Click, btnBiconditional.Click, OpenParen.Click, CloseParen.Click
        Dim button = DirectCast(sender, Button)
        txtExpression.SelectedText = button.Text.Trim()
        txtExpression.Focus()
    End Sub

    Private Function StatementOperator() As String
        If rbAnd.Checked Then Return "And"
        If rbOr.Checked Then Return "Or"
        If rbImplication.Checked Then Return "Implication"
        If rbBicon.Checked Then Return "Biconditional"
        Return ""
    End Function

    Private Sub SaveProject(sender As Object, e As EventArgs) Handles btn_save.Click
        Try
            Dim project As New ProjectData With {
                .Expression = txtExpression.Text, .OutputFormat = OutputFormat(),
                .StatementA = tbStatementA.Text, .StatementB = tbStatementB.Text,
                .NegateA = cbNegateStatementA.Checked, .NegateB = cbNegateStatementB.Checked,
                .StatementOperator = StatementOperator()}
            project.ValidateContent()
            Dim name = Global.Microsoft.VisualBasic.Interaction.InputBox("Enter a name for your project:", "Save Project", If(projectName, "My Project"))
            If String.IsNullOrWhiteSpace(name) Then Return
            project.Name = name.Trim()
            projectFileName = store.SaveProject(project, projectFileName)
            projectName = project.Name
            RaiseEvent ProjectSaved(Me, EventArgs.Empty)
            MessageBox.Show("Your project was saved on this PC. Open it from My Projects.", "Project Saved", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            MessageBox.Show("Could not save your project: " & ex.Message, "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Public Sub OpenProject(fileName As String)
        Dim project = store.LoadProject(fileName)
        Dim table = If(project.HasExpression, TruthTableBuilder.Build(project.Expression, project.OutputFormat), Nothing)
        ClearTruthTable()
        txtExpression.Text = project.Expression
        rbBinary.Checked = project.OutputFormat = "Binary"
        rbTF.Checked = project.OutputFormat = "TF"
        rbBoth.Checked = project.OutputFormat = "Both"
        tbStatementA.Text = project.StatementA
        tbStatementB.Text = project.StatementB
        cbNegateStatementA.Checked = project.NegateA
        cbNegateStatementB.Checked = project.NegateB
        rbAnd.Checked = project.StatementOperator = "And"
        rbOr.Checked = project.StatementOperator = "Or"
        rbImplication.Checked = project.StatementOperator = "Implication"
        rbBicon.Checked = project.StatementOperator = "Biconditional"
        tbOutput.Clear()
        If project.HasCompleteStatements Then GenerateStatements(Me, EventArgs.Empty)
        If table IsNot Nothing Then
            displayedExpression = project.Expression
            dgvTruthTable.DataSource = table
        End If
        projectFileName = fileName
        projectName = project.Name
    End Sub

    Private Sub ClearAll(sender As Object, e As EventArgs) Handles btn_clearall.Click
        If MessageBox.Show("Clear all entered information? Saved projects will remain available.", "Clear All", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        ClearTruthTable()
        txtExpression.Clear()
        tbStatementA.Clear()
        tbStatementB.Clear()
        tbOutput.Clear()
        rbTF.Checked = True
        rbAnd.Checked = False
        rbOr.Checked = False
        rbImplication.Checked = False
        rbBicon.Checked = False
        cbNegateStatementA.Checked = False
        cbNegateStatementB.Checked = False
        projectFileName = Nothing
        projectName = Nothing
        UpdateOutputFormat()
    End Sub

    Private Sub GenerateStatements(sender As Object, e As EventArgs) Handles btnGenerate.Click
        If String.IsNullOrWhiteSpace(tbStatementA.Text) OrElse String.IsNullOrWhiteSpace(tbStatementB.Text) Then
            MessageBox.Show("Enter both statements first.", "Logical Statements", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        Dim sentenceA = tbStatementA.Text.Trim()
        Dim sentenceB = tbStatementB.Text.Trim()
        If cbNegateStatementA.Checked Then sentenceA = TruthTableBuilder.NegateSentence(sentenceA)
        If cbNegateStatementB.Checked Then sentenceB = TruthTableBuilder.NegateSentence(sentenceB)
        Select Case StatementOperator()
            Case "And" : tbOutput.Text = "(" & sentenceA & ") and (" & sentenceB & ")"
            Case "Or" : tbOutput.Text = "(" & sentenceA & ") or (" & sentenceB & ")"
            Case "Implication" : tbOutput.Text = "If (" & sentenceA & "), then (" & sentenceB & ")"
            Case "Biconditional" : tbOutput.Text = "(" & sentenceA & ") if and only if (" & sentenceB & ")"
            Case Else : MessageBox.Show("Choose a logical operator first.", "Logical Statements", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Select
    End Sub

    Private Sub ClearStatementA(sender As Object, e As EventArgs) Handles btnClrStatementA.Click
        tbStatementA.Clear()
        tbOutput.Clear()
    End Sub

    Private Sub ClearStatementB(sender As Object, e As EventArgs) Handles btnClrStatementB.Click
        tbStatementB.Clear()
        tbOutput.Clear()
    End Sub
End Class
