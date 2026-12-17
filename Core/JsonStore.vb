Imports System.IO
Imports System.Text
Imports System.Text.Encodings.Web
Imports System.Text.Json

' 進行状態の保存JSON(標準ライブラリのみ)。
Public Module JsonStore
    Private ReadOnly Options As New JsonSerializerOptions With {
        .WriteIndented = True,
        .Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping}

    Public Function SerializeSession(state As SessionState) As String
        Return JsonSerializer.Serialize(state, Options)
    End Function

    Public Function DeserializeSession(json As String) As SessionState
        Dim state = JsonSerializer.Deserialize(Of SessionState)(json, Options)
        If state Is Nothing Then state = New SessionState()
        If state.Participants Is Nothing Then state.Participants = New System.Collections.Generic.List(Of Participant)()
        If state.DiceLog Is Nothing Then state.DiceLog = New System.Collections.Generic.List(Of DiceLogEntry)()
        If state.RoundLog Is Nothing Then state.RoundLog = New System.Collections.Generic.List(Of String)()
        If state.Round < 1 Then state.Round = 1
        For Each p In state.Participants
            If p.StatusEffects Is Nothing Then p.StatusEffects = New System.Collections.Generic.List(Of StatusEffect)()
            If p.Name Is Nothing Then p.Name = ""
            If p.StatusNote Is Nothing Then p.StatusNote = ""
            If p.Memo Is Nothing Then p.Memo = ""
        Next
        If state.Title Is Nothing Then state.Title = "セッション"
        If state.Memo Is Nothing Then state.Memo = ""
        Return state
    End Function

    Public Sub SaveSession(path As String, state As SessionState)
        File.WriteAllText(path, SerializeSession(state), New UTF8Encoding(False))
    End Sub

    Public Function LoadSession(path As String) As SessionState
        Return DeserializeSession(File.ReadAllText(path, Encoding.UTF8))
    End Function
End Module
