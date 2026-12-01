Public Class UCHome
    Private ReadOnly store As New LocalDataStore()
    Private ReadOnly projectActions As New FlowLayoutPanel()
    Private ReadOnly viewExpressionButton As New Button()
    Private projectFileName As String
    Private projectName As String
    Private displayedExpression As String
    Private wrappedExpression As String
    Private wrappedExpressionWidth As Integer
    Private wrappedExpressionFont As Font
    Public Event ProjectSaved As EventHandler

    Public Sub New()
        InitializeComponent()
        ConfigureWorkspace()
        ConfigureResults()
        dgvTruthTable.VirtualMode = False
        dgvTruthTable.ReadOnly = True
        dgvTruthTable.AllowUserToAddRows = False
        dgvTruthTable.AllowUserToDeleteRows = False
        txtExpression.MaxLength = BoolExpr.MaxExpressionLength
        rbTF.Checked = True
        UpdateOutputFormat()
    End Sub

    Private Sub ConfigureResults()
        dgvTruthTable.Font = New Font(Font.FontFamily, 12.0F)
        dgvTruthTable.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells
        dgvTruthTable.ScrollBars = ScrollBars.Both

        viewExpressionButton.Name = "ViewExpressionButton"
        viewExpressionButton.Text = "View full expression"
        viewExpressionButton.Font = New Font(Font.FontFamily, 10.0F)
        viewExpressionButton.AutoSize = True
        viewExpressionButton.Enabled = False
        AddHandler viewExpressionButton.Click, AddressOf ViewExpression
        Dim actions As New FlowLayoutPanel With {
            .Dock = DockStyle.Top, .Height = viewExpressionButton.PreferredSize.Height + viewExpressionButton.Margin.Vertical,
            .FlowDirection = FlowDirection.RightToLeft, .WrapContents = False}
        actions.Controls.Add(viewExpressionButton)
        resultTB.Controls.Add(actions)
    End Sub

    Private Sub ConfigureResultColumn(sender As Object, e As DataGridViewColumnEventArgs) Handles dgvTruthTable.ColumnAdded
        Dim column = e.Column
        If column.DataPropertyName = "Expression" Then
            column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            column.MinimumWidth = dgvTruthTable.Font.Height * 10
            column.DefaultCellStyle.WrapMode = DataGridViewTriState.True
        Else
            column.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            column.Width = dgvTruthTable.Font.Height * If(column.DataPropertyName = "Result", 5, 4)
        End If
    End Sub

    Private Sub FormatResultCell(sender As Object, e As DataGridViewCellFormattingEventArgs) Handles dgvTruthTable.CellFormatting
        If dgvTruthTable.Columns(e.ColumnIndex).DataPropertyName <> "Expression" OrElse Not TypeOf e.Value Is String Then Return
        Dim width = Math.Max(1, dgvTruthTable.Columns(e.ColumnIndex).Width - e.CellStyle.Padding.Horizontal - 12)
        Dim font = e.CellStyle.Font
        If wrappedExpression Is Nothing OrElse width <> wrappedExpressionWidth OrElse font IsNot wrappedExpressionFont Then
            wrappedExpression = WrapExpression(DirectCast(e.Value, String), font, width)
            wrappedExpressionWidth = width
            wrappedExpressionFont = font
        End If
        e.Value = wrappedExpression
        e.FormattingApplied = True
    End Sub

    Private Shared Function WrapExpression(expression As String, font As Font, width As Integer) As String
        Const flags As TextFormatFlags = TextFormatFlags.NoPadding Or TextFormatFlags.NoPrefix Or TextFormatFlags.SingleLine
        Dim lines As New List(Of String)()
        For Each line In expression.Replace(vbCrLf, vbLf).Replace(vbCr, vbLf).Split(ChrW(10))
            If line.Length = 0 Then lines.Add(String.Empty)
            Dim start = 0
            While start < line.Length
                ' Split at the last character that fits, including expressions without spaces.
                Dim low = 1
                Dim high = line.Length - start
                Dim count = 1
                While low <= high
                    Dim middle = low + (high - low) \ 2
                    Dim textWidth = TextRenderer.MeasureText(line.Substring(start, middle), font, Size.Empty, flags).Width
                    If textWidth <= width Then
                        count = middle
                        low = middle + 1
                    Else
                        high = middle - 1
                    End If
                End While
                lines.Add(line.Substring(start, count))
                start += count
            End While
        Next
        Return String.Join(vbCrLf, lines)
    End Function

    Private Sub ViewExpression(sender As Object, e As EventArgs)
        If String.IsNullOrEmpty(displayedExpression) Then Return
        Using viewer = CreateExpressionViewer()
            viewer.ShowDialog(FindForm())
        End Using
    End Sub

    Private Function CreateExpressionViewer() As Form
        Dim viewer As New Form With {
            .Text = "Full expression", .StartPosition = FormStartPosition.CenterParent,
            .ShowInTaskbar = False, .ClientSize = New Size(600, 280), .MinimumSize = New Size(340, 200),
            .Padding = New Padding(10)}
        Dim preview As New TextBox With {
            .Name = "FullExpressionText", .Dock = DockStyle.Fill, .Multiline = True, .ReadOnly = True,
            .WordWrap = True, .ScrollBars = ScrollBars.Vertical, .Font = dgvTruthTable.Font, .Text = displayedExpression}
        Dim closeButton As New Button With {.Text = "Close", .AutoSize = True, .DialogResult = DialogResult.Cancel}
        Dim copyButton As New Button With {.Text = "Copy expression", .AutoSize = True}
        AddHandler copyButton.Click, Sub()
                                         preview.SelectAll()
                                         preview.Copy()
                                     End Sub
        Dim actions As New FlowLayoutPanel With {
            .Dock = DockStyle.Bottom, .Height = closeButton.PreferredSize.Height + closeButton.Margin.Vertical,
            .FlowDirection = FlowDirection.RightToLeft, .WrapContents = False}
        actions.Controls.AddRange({closeButton, copyButton})
        viewer.Controls.AddRange({preview, actions})
        viewer.CancelButton = closeButton
        Return viewer
    End Function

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
            ShowTruthTable(table, txtExpression.Text)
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

    Private Sub ShowTruthTable(table As DataTable, expression As String)
        displayedExpression = expression
        wrappedExpression = Nothing
        dgvTruthTable.DataSource = table
        viewExpressionButton.Enabled = table IsNot Nothing
    End Sub

    Private Sub ClearTruthTable()
        ShowTruthTable(Nothing, Nothing)
    End Sub

    Private Sub AppendSymbol(sender As Object, e As EventArgs) Handles btnVariableA.Click, btnVariableB.Click, btnVariableC.Click, btnVariableD.Click, btnNot.Click, btnAnd.Click, btnOr.Click, btnImplication.Click, btnBiconditional.Click, OpenParen.Click, CloseParen.Click
        Dim symbol = DirectCast(sender, Button).Text.Trim()
        Dim start = txtExpression.SelectionStart
        Dim length = txtExpression.SelectionLength
        txtExpression.Focus()
        txtExpression.Select(start, length)
        If txtExpression.TextLength - length + symbol.Length > txtExpression.MaxLength Then Return
        txtExpression.SelectedText = symbol
        txtExpression.Select(start + symbol.Length, 0)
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
        txtExpression.Select(txtExpression.TextLength, 0)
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
            ShowTruthTable(table, project.Expression)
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
