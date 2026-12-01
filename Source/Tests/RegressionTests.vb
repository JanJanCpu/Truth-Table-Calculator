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
        store.DeleteProject(fileName)
        Check(store.ProjectFiles().Length = 0, "Delete project")
        File.Delete(feedbackPath)
        Directory.Delete(store.ProjectsDirectory)
        Directory.Delete(store.FeedbackDirectory)
        Directory.Delete(root)
    End Sub
End Module
