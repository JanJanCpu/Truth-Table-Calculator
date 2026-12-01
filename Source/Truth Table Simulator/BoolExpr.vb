Imports System
Imports System.Collections.Generic
Imports System.Linq

Public Class BoolExpr
    Public Const MaxVariables As Integer = 10
    Public Const MaxExpressionLength As Integer = 4096
    Private ReadOnly expression As List(Of Token)

    Public Sub New(input As String)
        If String.IsNullOrWhiteSpace(input) Then Throw New FormatException("Enter a logical expression first.")
        If input.Length > MaxExpressionLength Then Throw New FormatException("The expression is too long (maximum 4096 characters).")
        expression = ShuntingYard(Token.Tokenize(input))
        If GetBoolVars().Count > MaxVariables Then Throw New FormatException("Use at most 10 different variables (1024 truth-table rows).")
    End Sub

    Public Function Solve() As Boolean
        Dim values As New Stack(Of Boolean)()
        For Each t In expression
            If t.Category = Token.TokenCategory.Bool Then
                values.Push(t.BoolVal)
            Else
                If values.Count < t.ArgCount Then Throw New FormatException("An operator is missing a value.")
                Dim right = values.Pop()
                If t.Symbol = "~"c Then
                    values.Push(Not right)
                    Continue For
                End If
                Dim left = values.Pop()
                Select Case t.Symbol
                    Case "∧"c : values.Push(left And right)
                    Case "∨"c : values.Push(left Or right)
                    Case "^"c : values.Push(left Xor right)
                    Case "→"c : values.Push(Not left Or right)
                    Case "↔"c : values.Push(left = right)
                    Case Else : Throw New FormatException("Unknown logical operator.")
                End Select
            End If
        Next
        If values.Count <> 1 Then Throw New FormatException("The expression must produce exactly one result.")
        Return values.Pop()
    End Function

    Private Shared Function ShuntingYard(tokens As List(Of Token)) As List(Of Token)
        Dim output As New List(Of Token)()
        Dim operators As New Stack(Of Token)()
        Dim needsValue = True
        Dim depth = 0
        For Each t In tokens
            Select Case t.Category
                Case Token.TokenCategory.Bool
                    If Not needsValue Then Throw New FormatException("An operator is missing between values.")
                    output.Add(t)
                    needsValue = False
                Case Token.TokenCategory.LeftParen
                    If Not needsValue Then Throw New FormatException("An operator is missing before '('.")
                    operators.Push(t)
                    depth += 1
                    needsValue = True
                Case Token.TokenCategory.RightParen
                    If depth = 0 Then Throw New FormatException("There is an unmatched ')'.")
                    If needsValue Then Throw New FormatException("A value is missing before ')'.")
                    While operators.Peek().Category <> Token.TokenCategory.LeftParen
                        output.Add(operators.Pop())
                    End While
                    operators.Pop()
                    depth -= 1
                    needsValue = False
                Case Token.TokenCategory.Op
                    If t.ArgCount = 1 Then
                        If Not needsValue Then Throw New FormatException("NOT must come before a value.")
                    Else
                        If needsValue Then Throw New FormatException("A value is missing before an operator.")
                        needsValue = True
                    End If
                    While operators.Count > 0 AndAlso operators.Peek().Category = Token.TokenCategory.Op AndAlso
                          (operators.Peek().Precedence > t.Precedence OrElse (t.IsLeftAssoc AndAlso operators.Peek().Precedence = t.Precedence))
                        output.Add(operators.Pop())
                    End While
                    operators.Push(t)
            End Select
        Next
        If depth <> 0 Then Throw New FormatException("There is an unmatched '('.")
        If needsValue Then Throw New FormatException("The expression ends before a value is supplied.")
        While operators.Count > 0
            output.Add(operators.Pop())
        End While
        Return output
    End Function

    Public Function GetBoolVars() As List(Of Char)
        Return expression.Where(Function(t) t.IsVariable).Select(Function(t) t.Symbol).Distinct().OrderBy(Function(c) c).ToList()
    End Function

    Public Function SetValue(c As Char, value As Boolean) As Boolean
        Dim found = False
        For Each t In expression
            If t.IsVariable AndAlso t.Symbol = Char.ToUpperInvariant(c) Then
                t.BoolVal = value
                found = True
            End If
        Next
        Return found
    End Function
End Class

Public Class Token
    Public Enum TokenCategory
        Bool
        Op
        LeftParen
        RightParen
    End Enum

    Public Property Category As TokenCategory
    Public Property Symbol As Char
    Public Property BoolVal As Boolean
    Public Property IsVariable As Boolean
    Public Property Precedence As Integer
    Public Property ArgCount As Integer
    Public Property IsLeftAssoc As Boolean = True

    Public Shared Function Tokenize(input As String) As List(Of Token)
        Dim text = input.Replace("<=>", "↔").Replace("<->", "↔").Replace("=>", "→").Replace("->", "→").ToUpperInvariant()
        Dim tokens As New List(Of Token)()
        For Each c In text
            If Char.IsWhiteSpace(c) Then Continue For
            Dim t As New Token With {.Symbol = c}
            Select Case c
                Case "A"c To "Z"c
                    t.Category = TokenCategory.Bool
                    t.IsVariable = True
                Case "0"c, "1"c
                    t.Category = TokenCategory.Bool
                    t.BoolVal = (c = "1"c)
                Case "("c : t.Category = TokenCategory.LeftParen
                Case ")"c : t.Category = TokenCategory.RightParen
                Case "~"c, "!"c, "¬"c
                    t.Symbol = "~"c
                    t.Category = TokenCategory.Op
                    t.ArgCount = 1
                    t.Precedence = 6
                    t.IsLeftAssoc = False
                Case "∧"c, "*"c, "&"c
                    t = BinaryOperator("∧"c, 5)
                Case "^"c, "⊕"c
                    t = BinaryOperator("^"c, 4)
                Case "∨"c, "+"c, "|"c
                    t = BinaryOperator("∨"c, 3)
                Case "→"c
                    t = BinaryOperator(c, 2)
                    t.IsLeftAssoc = False
                Case "↔"c
                    t = BinaryOperator(c, 1)
                Case Else
                    Throw New FormatException("Unsupported character '" & c & "'. Use A-Z, 0, 1, logical operators, and parentheses.")
            End Select
            If tokens.Count > 0 Then
                Dim previous = tokens(tokens.Count - 1)
                Dim endsValue = previous.Category = TokenCategory.Bool OrElse previous.Category = TokenCategory.RightParen
                Dim startsValue = t.Category = TokenCategory.Bool OrElse t.Category = TokenCategory.LeftParen OrElse t.ArgCount = 1
                If endsValue AndAlso startsValue Then tokens.Add(BinaryOperator("∧"c, 5))
            End If
            tokens.Add(t)
        Next
        Return tokens
    End Function

    Private Shared Function BinaryOperator(symbol As Char, precedence As Integer) As Token
        Return New Token With {.Symbol = symbol, .Category = TokenCategory.Op, .Precedence = precedence, .ArgCount = 2}
    End Function
End Class

Public Module TruthTableBuilder
    Public Function Build(input As String, outputFormat As String) As System.Data.DataTable
        If outputFormat <> "Binary" AndAlso outputFormat <> "TF" AndAlso outputFormat <> "Both" Then
            Throw New ArgumentException("Choose an output format first.")
        End If
        Dim parsed As New BoolExpr(input)
        Dim variables = parsed.GetBoolVars()
        Dim table As New System.Data.DataTable()
        For Each variable In variables
            table.Columns.Add("Variable " & variable)
        Next
        table.Columns.Add("Expression")
        table.Columns.Add("Result")
        For rowIndex = 0 To (1 << variables.Count) - 1
            Dim row = table.NewRow()
            For i = 0 To variables.Count - 1
                Dim value = (rowIndex And (1 << i)) <> 0
                parsed.SetValue(variables(i), value)
                row(i) = FormatValue(value, outputFormat)
            Next
            row("Expression") = input
            row("Result") = FormatValue(parsed.Solve(), outputFormat)
            table.Rows.Add(row)
        Next
        Return table
    End Function

    Private Function FormatValue(value As Boolean, outputFormat As String) As String
        Select Case outputFormat
            Case "Binary" : Return If(value, "1", "0")
            Case "TF" : Return If(value, "T", "F")
            Case Else : Return If(value, "T (1)", "F (0)")
        End Select
    End Function

    Public Function NegateSentence(sentence As String) As String
        Return "It is not the case that (" & sentence.Trim() & ")"
    End Function
End Module
