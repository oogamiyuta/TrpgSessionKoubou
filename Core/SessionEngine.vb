Imports System
Imports System.Collections.Generic
Imports System.Linq

' 進行ロジック: イニシアチブ順ソート / ターン・ラウンド進行 / HP増減 / ダイスログ。
' 画面から切り離してselftestで機械判定できる形にする。
Public Module SessionEngine
    Public Const FreeMaxParticipants As Integer = 8

    ' イニシアチブ降順、同値は登録順(OrderIndex昇順)で安定させる。
    ' 現在手番の参加者はソート後も同じ人を指すよう付け替える。
    Public Sub SortByInitiative(state As SessionState)
        If state Is Nothing OrElse state.Participants.Count = 0 Then Return
        Dim current As Participant = Nothing
        If state.CurrentIndex >= 0 AndAlso state.CurrentIndex < state.Participants.Count Then
            current = state.Participants(state.CurrentIndex)
        End If
        state.Participants = state.Participants.
            OrderByDescending(Function(p) p.Initiative).
            ThenBy(Function(p) p.OrderIndex).ToList()
        If current IsNot Nothing Then
            state.CurrentIndex = state.Participants.IndexOf(current)
        Else
            state.CurrentIndex = 0
        End If
    End Sub

    ' maxCount=0 は無制限(有料版)。上限超過時はFalseで人数は変わらない。
    Public Function AddParticipant(state As SessionState, p As Participant, maxCount As Integer) As Boolean
        If state Is Nothing OrElse p Is Nothing Then Return False
        If maxCount > 0 AndAlso state.Participants.Count >= maxCount Then Return False
        p.OrderIndex = If(state.Participants.Count = 0, 0, state.Participants.Max(Function(x) x.OrderIndex) + 1)
        If p.HpMax < 0 Then p.HpMax = 0
        p.HpCurrent = ClampHp(p.HpCurrent, p.HpMax)
        state.Participants.Add(p)
        SortByInitiative(state)
        Return True
    End Function

    Public Function ClampHp(value As Integer, hpMax As Integer) As Integer
        If value < 0 Then Return 0
        Dim cap = Math.Max(0, hpMax)
        If value > cap Then Return cap
        Return value
    End Function

    ' delta負=ダメージ、正=回復。下限0・上限HP最大値。
    Public Function AdjustHp(p As Participant, delta As Integer) As Integer
        If p Is Nothing Then Return 0
        p.HpCurrent = ClampHp(p.HpCurrent + delta, p.HpMax)
        Return p.HpCurrent
    End Function

    Public Function CurrentParticipant(state As SessionState) As Participant
        If state Is Nothing OrElse state.Participants.Count = 0 Then Return Nothing
        If state.CurrentIndex < 0 OrElse state.CurrentIndex >= state.Participants.Count Then
            state.CurrentIndex = 0
        End If
        Return state.Participants(state.CurrentIndex)
    End Function

    ' 次へ: 末尾の次は先頭へ戻りラウンド繰り上がり。戻り値はラウンドが上がったか。
    Public Function NextTurn(state As SessionState) As Boolean
        If state Is Nothing OrElse state.Participants.Count = 0 Then Return False
        state.CurrentIndex += 1
        If state.CurrentIndex >= state.Participants.Count Then
            state.CurrentIndex = 0
            state.Round += 1
            state.RoundLog.Add("ラウンド" & state.Round & "開始")
            Return True
        End If
        Return False
    End Function

    ' 前へ: 先頭から戻ると前ラウンド末尾。ラウンド1の先頭では末尾へ回りラウンドは1のまま。
    Public Function PrevTurn(state As SessionState) As Boolean
        If state Is Nothing OrElse state.Participants.Count = 0 Then Return False
        state.CurrentIndex -= 1
        If state.CurrentIndex < 0 Then
            state.CurrentIndex = state.Participants.Count - 1
            If state.Round > 1 Then
                state.Round -= 1
                Return True
            End If
        End If
        Return False
    End Function

    Public Function AddDiceLog(state As SessionState, text As String) As DiceLogEntry
        If state Is Nothing Then Return Nothing
        Dim actor = CurrentParticipant(state)
        Dim entry As New DiceLogEntry With {
            .Round = state.Round,
            .ActorName = If(actor Is Nothing, "", actor.Name),
            .Text = If(text, "")}
        state.DiceLog.Add(entry)
        Return entry
    End Function
End Module
