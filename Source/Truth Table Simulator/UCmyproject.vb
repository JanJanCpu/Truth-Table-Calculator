Public Class UCmyproject
    Private ReadOnly store As New LocalDataStore()
    Private ReadOnly projectsGrid As New DataGridView()
    Public Event ProjectSelected As Action(Of String)

    Public Sub New()
        InitializeComponent()
        GroupBox1.Visible = False
        GroupBox2.Visible = False
        GroupBox3.Visible = False
        GroupBox4.Visible = False
        GroupBox5.Visible = False
        projectsGrid.Location = New Point(40, 135)
        projectsGrid.Size = New Size(Width - 80, Height - 175)
        projectsGrid.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
        projectsGrid.BackgroundColor = BackColor
        projectsGrid.ReadOnly = True
        projectsGrid.AllowUserToAddRows = False
        projectsGrid.AllowUserToDeleteRows = False
        projectsGrid.RowHeadersVisible = False
        projectsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        projectsGrid.Columns.Add("FileName", "File")
        projectsGrid.Columns("FileName").Visible = False
        projectsGrid.Columns.Add("ProjectName", "Project Name")
        projectsGrid.Columns.Add("Expression", "Expression")
        projectsGrid.Columns.Add(New DataGridViewButtonColumn With {.Name = "ViewProject", .HeaderText = "Open", .Text = "View", .UseColumnTextForButtonValue = True, .FillWeight = 30})
        projectsGrid.Columns.Add(New DataGridViewButtonColumn With {.Name = "DeleteProject", .HeaderText = "Remove", .Text = "Delete", .UseColumnTextForButtonValue = True, .FillWeight = 30})
        Controls.Add(projectsGrid)
        projectsGrid.BringToFront()
        AddHandler projectsGrid.CellContentClick, AddressOf ProjectAction
    End Sub

    Public Sub RefreshProjects()
        projectsGrid.Rows.Clear()
        Try
            For Each filePath In store.ProjectFiles().OrderByDescending(Function(p) IO.File.GetLastWriteTimeUtc(p))
                Dim fileName = IO.Path.GetFileName(filePath)
                Try
                    Dim project = store.LoadProject(fileName)
                    projectsGrid.Rows.Add(fileName, project.Name, project.Expression)
                Catch ex As Exception
                    projectsGrid.Rows.Add(fileName, "Unreadable project", "Open to see the error, or delete this file.")
                End Try
            Next
        Catch ex As Exception
            MessageBox.Show("Could not list saved projects: " & ex.Message, "My Projects", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub ProjectAction(sender As Object, e As DataGridViewCellEventArgs)
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return
        Dim row = projectsGrid.Rows(e.RowIndex)
        Dim fileName = CStr(row.Cells("FileName").Value)
        Try
            Select Case projectsGrid.Columns(e.ColumnIndex).Name
                Case "ViewProject"
                    RaiseEvent ProjectSelected(fileName)
                Case "DeleteProject"
                    If MessageBox.Show("Delete this saved project?", "Delete Project", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
                    store.DeleteProject(fileName)
                    RefreshProjects()
            End Select
        Catch ex As Exception
            MessageBox.Show("Could not open or delete the project: " & ex.Message, "My Projects", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub
End Class