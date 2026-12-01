Imports System
Imports System.IO
Imports System.Xml
Imports System.Xml.Serialization

Public Class ProjectData
    Public Property Name As String
    Public Property Expression As String
    Public Property OutputFormat As String = "TF"
    Public Property StatementA As String
    Public Property StatementB As String
    Public Property NegateA As Boolean
    Public Property NegateB As Boolean
    Public Property StatementOperator As String = "And"

    Friend ReadOnly Property HasExpression As Boolean
        Get
            Return Not String.IsNullOrWhiteSpace(Expression)
        End Get
    End Property

    Friend ReadOnly Property HasCompleteStatements As Boolean
        Get
            If String.IsNullOrWhiteSpace(StatementA) OrElse String.IsNullOrWhiteSpace(StatementB) Then Return False
            Select Case StatementOperator
                Case "And", "Or", "Implication", "Biconditional"
                    Return True
                Case Else
                    Return False
            End Select
        End Get
    End Property

    Friend Sub ValidateContent()
        If HasExpression Then
            Dim checkedExpression As New BoolExpr(Expression)
        ElseIf Not HasCompleteStatements Then
            Throw New ArgumentException("Enter a truth-table expression or enter both statements and choose a logical operator.")
        End If
        If OutputFormat <> "Binary" AndAlso OutputFormat <> "TF" AndAlso OutputFormat <> "Both" Then Throw New ArgumentException("Choose an output format.")
    End Sub
End Class

Public Class FeedbackData
    Public Property Rating As Integer
    Public Property Comment As String
    Public Property CreatedUtc As DateTime
End Class

Public Class LocalDataStore
    Public ReadOnly Property ProjectsDirectory As String
    Public ReadOnly Property FeedbackDirectory As String

    Public Sub New(Optional rootDirectory As String = Nothing)
        If rootDirectory Is Nothing Then rootDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TruthTableSimulator")
        ProjectsDirectory = Path.Combine(rootDirectory, "Projects")
        FeedbackDirectory = Path.Combine(rootDirectory, "Feedback")
    End Sub

    Public Function ProjectFiles() As String()
        If Not Directory.Exists(ProjectsDirectory) Then Return New String() {}
        Return Directory.GetFiles(ProjectsDirectory, "*.xml")
    End Function

    Public Function SaveProject(project As ProjectData, Optional fileName As String = Nothing) As String
        If project Is Nothing OrElse String.IsNullOrWhiteSpace(project.Name) Then Throw New ArgumentException("Enter a project name.")
        project.ValidateContent()
        If fileName Is Nothing Then fileName = Guid.NewGuid().ToString("N") & ".xml"
        WriteXml(ProjectPath(fileName), project)
        Return fileName
    End Function

    Public Function LoadProject(fileName As String) As ProjectData
        Dim filePath = ProjectPath(fileName)
        If New FileInfo(filePath).Length > 1024 * 1024 Then Throw New InvalidDataException("The project file is too large.")
        Dim settings As New XmlReaderSettings With {.DtdProcessing = DtdProcessing.Prohibit, .XmlResolver = Nothing}
        Using reader = XmlReader.Create(filePath, settings)
            Return DirectCast(New XmlSerializer(GetType(ProjectData)).Deserialize(reader), ProjectData)
        End Using
    End Function

    Public Sub DeleteProject(fileName As String)
        File.Delete(ProjectPath(fileName))
    End Sub

    Public Sub SaveFeedback(rating As Integer, comment As String)
        If rating < 1 OrElse rating > 5 Then Throw New ArgumentException("Select a rating from 1 to 5.")
        Dim feedback As New FeedbackData With {.Rating = rating, .Comment = comment.Trim(), .CreatedUtc = DateTime.UtcNow}
        WriteXml(Path.Combine(FeedbackDirectory, Guid.NewGuid().ToString("N") & ".xml"), feedback)
    End Sub

    Private Function ProjectPath(fileName As String) As String
        If String.IsNullOrWhiteSpace(fileName) OrElse Path.GetFileName(fileName) <> fileName OrElse Not fileName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) Then
            Throw New ArgumentException("Invalid project file name.")
        End If
        Return Path.Combine(ProjectsDirectory, fileName)
    End Function

    Private Shared Sub WriteXml(filePath As String, value As Object)
        Directory.CreateDirectory(Path.GetDirectoryName(filePath))
        Dim temporaryPath = filePath & "." & Guid.NewGuid().ToString("N") & ".tmp"
        Try
            Using stream As New FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None)
                Dim serializer As New XmlSerializer(value.GetType())
                serializer.Serialize(stream, value)
                stream.Flush(True)
            End Using
            If File.Exists(filePath) Then
                File.Replace(temporaryPath, filePath, Nothing)
            Else
                File.Move(temporaryPath, filePath)
            End If
        Finally
            If File.Exists(temporaryPath) Then File.Delete(temporaryPath)
        End Try
    End Sub
End Class
