Imports System
Imports System.Data
Imports System.IO
Imports System.Linq
Imports System.Reflection
Imports System.Windows.Forms
Imports System.Xml.Serialization
Imports Truth_Table_Simulator

Module RegressionTests
    Private checks As Integer

    Private Sub Check(condition As Boolean, message As String)
        If Not condition Then Throw New Exception(message)
        checks += 1
    End Sub

    Private Sub Reject(action As Action, message As String)
        Try
            action()
        Catch ex As Exception
            checks += 1
            Return
        End Try
        Throw New Exception(message)
    End Sub

    Private Function Solve(input As String, a As Boolean, b As Boolean, c As Boolean) As Boolean
        Dim parsed As New BoolExpr(input)
        parsed.SetValue("A"c, a)
        parsed.SetValue("B"c, b)
        parsed.SetValue("C"c, c)
        Return parsed.Solve()
    End Function

    <STAThread>
    Sub Main()
        Try
            For bits = 0 To 7
                Dim a = (bits And 1) <> 0
                Dim b = (bits And 2) <> 0
                Dim c = (bits And 4) <> 0
                For Each op In {"∧", "*", "&"}
                    Check(Solve("A" & op & "B", a, b, c) = (a And b), "AND " & op)
                Next
                For Each op In {"∨", "+", "|"}
                    Check(Solve("A" & op & "B", a, b, c) = (a Or b), "OR " & op)
                Next
                For Each op In {"→", "->", "=>"}
                    Check(Solve("A" & op & "B", a, b, c) = (Not a Or b), "Implication " & op)
                Next
                For Each op In {"↔", "<->", "<=>"}
                    Check(Solve("A" & op & "B", a, b, c) = (a = b), "Biconditional " & op)
                Next
                For Each op In {"~", "!", "¬"}
                    Check(Solve(op & "A", a, b, c) = Not a, "NOT " & op)
                Next
                Check(Solve("A^B", a, b, c) = (a Xor b), "XOR")
                Check(Solve("A⊕B", a, b, c) = (a Xor b), "Unicode XOR")
                Check(Solve("A∨B→C", a, b, c) = (Not (a Or b) Or c), "OR before implication")
                Check(Solve("A→B→C", a, b, c) = (Not a Or (Not b Or c)), "Right associative implication")
                Check(Solve("(A→B)→C", a, b, c) = (Not (Not a Or b) Or c), "Parentheses override association")
                Check(Solve("A∨B∧C", a, b, c) = (a Or (b And c)), "AND before OR")
                Check(Solve("~A∧B∨C", a, b, c) = ((Not a And b) Or c), "NOT precedence")
                Check(Solve("A↔B→C", a, b, c) = (a = (Not b Or c)), "Biconditional precedence")
                Check(Solve("~~A", a, b, c) = a, "Double NOT")
                Check(Solve("a + b", a, b, c) = (a Or b), "Lowercase and spaces")
                For Each input In {"AB", "A B", "A(B)", "(A)B", "(A)(B)", "A~B"}
                    Check(Solve(input, a, b, c) = (a And If(input = "A~B", Not b, b)), "Implicit AND: " & input)
                Next
            Next
            For Each input In {"", " ", "()", "(A", "A)", ")A(", "A+", "*A", "A++B", "A&&B", "A=>", "A<=>", "2", "A=B", "A$B", "(A+)B"}
                Dim invalid = input
                Reject(Sub() TruthTableBuilder.Build(invalid, "TF"), "Accepted invalid expression: " & input)
            Next
            Reject(Sub() TruthTableBuilder.Build("ABCDEFGHIJK", "TF"), "Variable cap")
            Reject(Sub() TruthTableBuilder.Build(New String("~"c, 4096) & "A", "TF"), "Length cap")
            Reject(Sub() TruthTableBuilder.Build("A", ""), "Invalid output format")
            Check(TruthTableBuilder.Build("ABCDEFGHIJ", "TF").Rows.Count = 1024, "Ten-variable boundary")
            Check(TruthTableBuilder.Build("1", "TF").Rows.Count = 1, "Constant row count")
            For Each format In {"TF", "Binary", "Both"}
                Dim table = TruthTableBuilder.Build("A∧B", format)
                Check(table.Rows.Count = 4 AndAlso table.Columns.Count = 4, "Table dimensions")
                Check(CStr(table.Rows(0)("Result")) = If(format = "TF", "F", If(format = "Binary", "0", "F (0)")), "False output format")
                Check(CStr(table.Rows(3)("Result")) = If(format = "TF", "T", If(format = "Binary", "1", "T (1)")), "True output format")
            Next
            Check(TruthTableBuilder.NegateSentence("I like math") = "It is not the case that (I like math)", "Sentence negation")
            Check(TruthTableBuilder.NegateSentence("The sky is not blue") = "It is not the case that (The sky is not blue)", "Already negative sentence")
            TestStorageAndControls()
            Console.WriteLine("Passed " & checks & " regression checks.")
        Catch ex As Exception
            Console.Error.WriteLine(ex.ToString())
            Environment.ExitCode = 1
        End Try
    End Sub

    Private Sub TestStorageAndControls()
        Dim root = Path.Combine(Path.GetTempPath(), "TruthTableTests-" & Guid.NewGuid().ToString("N"))
        Dim store As New LocalDataStore(root)
        Check(store.ProjectFiles().Length = 0, "Empty project list")
        Dim data As New ProjectData With {.Name = "Math <&>", .Expression = "A∨B→C", .OutputFormat = "Both", .StatementA = "I like math", .StatementB = "It is useful", .NegateA = True, .StatementOperator = "Implication"}
        Dim fileName = store.SaveProject(data)
        Dim loaded = store.LoadProject(fileName)
        Check(loaded.Name = data.Name AndAlso loaded.Expression = data.Expression AndAlso loaded.StatementA = data.StatementA AndAlso loaded.NegateA, "Project round trip")
        data.Name = "Updated"
        Check(store.SaveProject(data, fileName) = fileName AndAlso store.ProjectFiles().Length = 1, "Update existing project")
        Check(store.LoadProject(fileName).Name = "Updated", "Updated contents")
        Using locked As New FileStream(Path.Combine(store.ProjectsDirectory, fileName), FileMode.Open, FileAccess.Read, FileShare.None)
            Reject(Sub() store.SaveProject(data, fileName), "Locked save must fail")
        End Using
        Check(Directory.GetFiles(store.ProjectsDirectory, "*.tmp").Length = 0 AndAlso store.LoadProject(fileName).Name = "Updated", "Failed save preserves project and cleans temp file")
        Reject(Sub() store.LoadProject("..\outside.xml"), "Reject path traversal")
        Reject(Sub() store.SaveFeedback(0, "test"), "Require feedback rating")
        store.SaveFeedback(4, "Works <&> offline")
        Dim feedbackPath = Directory.GetFiles(store.FeedbackDirectory).Single()
        Using reader = File.OpenRead(feedbackPath)
            Dim feedback = DirectCast(New XmlSerializer(GetType(FeedbackData)).Deserialize(reader), FeedbackData)
            Check(feedback.Rating = 4 AndAlso feedback.Comment = "Works <&> offline" AndAlso feedback.CreatedUtc.Kind = DateTimeKind.Utc, "Feedback persists")
        End Using
        Using home As New UCHome()
            GetType(UCHome).GetField("store", BindingFlags.NonPublic Or BindingFlags.Instance).SetValue(home, store)
            home.OpenProject(fileName)
            Dim grid = DirectCast(home.Controls.Find("dgvTruthTable", True).Single(), DataGridView)
            Check(DirectCast(grid.DataSource, DataTable).Rows.Count = 8, "Open restores truth table")
            Dim output = DirectCast(home.Controls.Find("tbOutput", True).Single(), TextBox)
            Check(output.Text.Contains("It is not the case that (I like math)"), "Open restores sentence settings")
            Dim binary = DirectCast(home.Controls.Find("rbBinary", True).Single(), RadioButton)
            binary.Checked = True
            Check(CStr(DirectCast(grid.DataSource, DataTable).Rows(0)(0)) = "0", "Changing format redraws table")
            Dim expressionBox = DirectCast(home.Controls.Find("txtExpression", True).Single(), TextBox)
            expressionBox.Text = "invalid?"
            DirectCast(home.Controls.Find("rbTF", True).Single(), RadioButton).Checked = True
            Check(DirectCast(grid.DataSource, DataTable).Rows.Count = 8, "Editing input does not break displayed format")
        End Using
        Using projects As New UCmyproject()
            GetType(UCmyproject).GetField("store", BindingFlags.NonPublic Or BindingFlags.Instance).SetValue(projects, store)
            projects.RefreshProjects()
            Dim grid = DirectCast(GetType(UCmyproject).GetField("projectsGrid", BindingFlags.NonPublic Or BindingFlags.Instance).GetValue(projects), DataGridView)
            Check(grid.Rows.Count = 1 AndAlso CStr(grid.Rows(0).Cells("ProjectName").Value) = "Updated", "My Projects lists stored projects")
        End Using
        Using dashboard As New Simulator()
            Check(dashboard.Controls.Count > 0, "Dashboard and all controls initialize")
        End Using
        TestStatementProjectsAndButtons(store)
        store.DeleteProject(fileName)
        Check(store.ProjectFiles().Length = 0, "Delete project")
        File.Delete(feedbackPath)
        Directory.Delete(store.ProjectsDirectory)
        Directory.Delete(store.FeedbackDirectory)
        Directory.Delete(root)
    End Sub

    Private Sub TestStatementProjectsAndButtons(store As LocalDataStore)
        Reject(Sub() store.SaveProject(New ProjectData With {.Name = "Incomplete", .StatementA = "It is raining"}), "Reject incomplete statement-only project")
        Dim fileName = store.SaveProject(New ProjectData With {
            .Name = "Statements only", .StatementA = "It is raining", .StatementB = "I take an umbrella",
            .StatementOperator = "Implication", .NegateB = True, .OutputFormat = "Binary"})

        Using dashboard As New Simulator()
            Check(dashboard.Text = "Truth Table Simulator 1.3", "Window title identifies the updated executable")
            Dim home = FindControl(Of UCHome)(dashboard, "UserControlHome1")
            Dim header = FindControl(Of Label)(home, "Label1").Parent
            For Each clientSize In {New Drawing.Size(1353, 690), New Drawing.Size(900, 550)}
                dashboard.ClientSize = clientSize
                dashboard.PerformLayout()
                For Each buttonName In {"btn_save", "btn_clearall"}
                    Dim action = FindControl(Of Button)(home, buttonName)
                    Check(action.Parent.Parent Is header AndAlso FitsInWindow(action, dashboard), buttonName & " stays in the visible Home header at " & clientSize.ToString())
                Next
            Next
            dashboard.ClientSize = New Drawing.Size(900, 550)
            dashboard.PerformLayout()
            Dim projects = FindControl(Of UCmyproject)(dashboard, "UCmyproject1")
            GetType(UCHome).GetField("store", BindingFlags.NonPublic Or BindingFlags.Instance).SetValue(home, store)
            GetType(UCmyproject).GetField("store", BindingFlags.NonPublic Or BindingFlags.Instance).SetValue(projects, store)
            Dim viewport = FindControl(Of Panel)(home, "HomeViewport")
            Check(viewport.AutoScroll AndAlso viewport.DisplayRectangle.Height > viewport.ClientSize.Height, "Home scrolls in a small window")
            Check(FitsInWindow(FindControl(Of Button)(dashboard, "FeedbackButton"), dashboard), "Feedback navigation remains visible in a small window")

            ClickControl(FindControl(Of Button)(dashboard, "MyProjectsbtn"))
            Dim projectGrid = FindControl(Of DataGridView)(projects, "projectsGrid")
            Dim row = projectGrid.Rows.Cast(Of DataGridViewRow)().Single(Function(item) CStr(item.Cells("FileName").Value) = fileName)
            Check(CStr(row.Cells("Expression").Value) = "Logical statements", "List describes a statement-only project")
            Dim viewCell = New DataGridViewCellEventArgs(projectGrid.Columns("ViewProject").Index, row.Index)
            GetType(DataGridView).GetMethod("OnCellContentClick", BindingFlags.NonPublic Or BindingFlags.Instance).Invoke(projectGrid, New Object() {viewCell})

            Dim expression = FindControl(Of TextBox)(home, "txtExpression")
            Dim output = FindControl(Of TextBox)(home, "tbOutput")
            Dim grid = FindControl(Of DataGridView)(home, "dgvTruthTable")
            Check(home.Parent.Controls.GetChildIndex(home) = 0, "View returns to Home")
            Check(expression.TextLength = 0 AndAlso grid.DataSource Is Nothing, "Opening statements does not create a truth table")
            Check(output.Text = "If (It is raining), then (It is not the case that (I take an umbrella))", "View restores the saved statements and negation")
            Check(FindControl(Of RadioButton)(home, "rbBinary").Checked, "View restores output format for statement-only saves")
            ClickControl(FindControl(Of Button)(home, "btnClrStatementB"))
            Check(output.TextLength = 0 AndAlso FindControl(Of TextBox)(home, "tbStatementB").TextLength = 0, "Statement clear removes stale output")

            expression.Text = "A+B"
            grid.BindingContext = New BindingContext()
            ClickControl(FindControl(Of Button)(home, "EnterBtn"))
            Check(DirectCast(grid.DataSource, DataTable).Rows.Count = 4, "Enter generates a table")
            Dim shortHeight = grid.Rows(0).GetPreferredHeight(0, DataGridViewAutoSizeRowMode.AllCells, True)
            Dim longExpression = String.Join("<->", Enumerable.Repeat("(A+B)", 20))
            expression.Text = longExpression
            ClickControl(FindControl(Of Button)(home, "EnterBtn"))
            Dim viewExpression = FindControl(Of Button)(home, "ViewExpressionButton")
            Check(viewExpression.Enabled AndAlso grid.Columns("Expression").DefaultCellStyle.WrapMode = DataGridViewTriState.True, "Expression is wrapped and has a full viewer")
            Dim wrapped = CStr(grid.Rows(0).Cells("Expression").FormattedValue)
            Check(wrapped.Contains(Environment.NewLine) AndAlso wrapped.Replace(Environment.NewLine, "") = longExpression, "Wrapping displays every character of an expression without spaces")
            Check(grid.Rows(0).GetPreferredHeight(0, DataGridViewAutoSizeRowMode.AllCells, True) > shortHeight, "A long expression without spaces expands the result row")
            expression.Text = "A"
            Dim createViewer = GetType(UCHome).GetMethod("CreateExpressionViewer", BindingFlags.NonPublic Or BindingFlags.Instance)
            Using viewer = DirectCast(createViewer.Invoke(home, Nothing), Form)
                Dim preview = FindControl(Of TextBox)(viewer, "FullExpressionText")
                Check(preview.Text = longExpression AndAlso preview.ReadOnly AndAlso preview.WordWrap AndAlso preview.ScrollBars = ScrollBars.Vertical, "Viewer preserves the full calculated expression for reading and copying")
            End Using
            ClickControl(FindControl(Of Button)(home, "ClrBtn"))
            Check(expression.TextLength = 0 AndAlso grid.DataSource Is Nothing AndAlso Not viewExpression.Enabled, "Clear removes the truth table and disables its viewer")

            ClickControl(FindControl(Of Button)(home, "OpenParen"))
            Check(expression.Text = "(" AndAlso expression.SelectionStart = 1 AndAlso expression.SelectionLength = 0, "First keypad click leaves a caret after the inserted symbol")
            ClickControl(FindControl(Of Button)(home, "btnVariableA"))
            ClickControl(FindControl(Of Button)(home, "CloseParen"))
            Check(expression.Text = "(A)" AndAlso expression.SelectionStart = 3 AndAlso expression.SelectionLength = 0, "Consecutive keypad clicks retain earlier characters")
            expression.Select(1, 0)
            ClickControl(FindControl(Of Button)(home, "btnVariableC"))
            Check(expression.Text = "(CA)" AndAlso expression.SelectionStart = 2 AndAlso expression.SelectionLength = 0, "Keypad inserts at the caret in the middle of an expression")
            expression.Select(1, 2)
            ClickControl(FindControl(Of Button)(home, "btnVariableB"))
            Check(expression.Text = "(B)" AndAlso expression.SelectionStart = 2 AndAlso expression.SelectionLength = 0, "Keypad replaces only the active selection")
            expression.Text = New String("A"c, expression.MaxLength)
            expression.Select(expression.TextLength, 0)
            ClickControl(FindControl(Of Button)(home, "CloseParen"))
            Check(expression.TextLength = expression.MaxLength AndAlso expression.SelectionLength = 0, "Keypad honors the expression length limit")

            ClickControl(FindControl(Of Button)(dashboard, "Databtn"))
            Dim data = FindControl(Of UCdata)(dashboard, "UCdata1")
            Check(DirectCast(data.Parent, Panel).AutoScroll AndAlso data.Parent.Parent.Controls.GetChildIndex(data.Parent) = 0, "Data opens in a scrolling page")
            For Each symbol In {"NegationSymbol", "ConjunctionSymbol", "DisjunctionSymbol", "ImplicationSymbol", "BiconditionalSymbol"}
                Check(Not FindControl(Of Label)(data, symbol).TabStop, "Data symbol is a reference label: " & symbol)
            Next

            ClickControl(FindControl(Of Button)(dashboard, "FeedbackButton"))
            Dim feedback = FindControl(Of UCfeedback)(dashboard, "UCfeedback1")
            Check(DirectCast(feedback.Parent, Panel).AutoScroll AndAlso feedback.Parent.Parent.Controls.GetChildIndex(feedback.Parent) = 0, "Feedback opens in a scrolling page")
            Dim rating = GetType(UCfeedback).GetField("rating", BindingFlags.NonPublic Or BindingFlags.Instance)
            ClickControl(FindControl(Of Label)(feedback, "StarLabel4"))
            Check(CInt(rating.GetValue(feedback)) = 4, "Feedback number selects rating")
            ClickControl(FindControl(Of PictureBox)(feedback, "pb_wstar2"))
            Check(CInt(rating.GetValue(feedback)) = 2, "Feedback star selects rating")
        End Using

        store.DeleteProject(fileName)
    End Sub

    Private Function FindControl(Of T As Control)(root As Control, name As String) As T
        Return DirectCast(root.Controls.Find(name, True).Single(), T)
    End Function

    Private Sub ClickControl(value As Control)
        GetType(Control).GetMethod("OnClick", BindingFlags.NonPublic Or BindingFlags.Instance).Invoke(value, New Object() {EventArgs.Empty})
    End Sub

    Private Function FitsInWindow(value As Control, window As Control) As Boolean
        Dim bounds = value.Bounds
        Dim parent = value.Parent
        While parent IsNot Nothing
            If Not parent.ClientRectangle.Contains(bounds) Then Return False
            If parent Is window Then Return True
            bounds.Offset(parent.Location)
            parent = parent.Parent
        End While
        Return False
    End Function
End Module
