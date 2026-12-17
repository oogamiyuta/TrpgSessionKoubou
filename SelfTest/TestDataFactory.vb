Imports System.Collections.Generic

' デモ・selftest用ダミーデータ(実在のセッション情報は使わない)
Public Module TestDataFactory
    Public Function SampleSession() As SessionState
        Dim state As New SessionState With {.Title = "サンプルセッション", .Round = 2, .Memo = "洞窟の奥でボス戦。松明は残り少ない。"}
        state.RoundLog.Add("ラウンド1開始")
        state.RoundLog.Add("ラウンド2開始")
        SessionEngine.AddParticipant(state, New Participant With {
            .Name = "アリス(戦士)", .Initiative = 18, .HpCurrent = 24, .HpMax = 30,
            .StatusNote = "", .Memo = "前衛"}, 0)
        SessionEngine.AddParticipant(state, New Participant With {
            .Name = "ゴブリンA", .Initiative = 15, .HpCurrent = 7, .HpMax = 12,
            .StatusNote = "毒(残り2)", .Memo = "敵", .IsEnemy = True}, 0)
        SessionEngine.AddParticipant(state, New Participant With {
            .Name = "ボブ(魔法使い)", .Initiative = 15, .HpCurrent = 14, .HpMax = 18,
            .StatusNote = "", .Memo = "後衛"}, 0)
        SessionEngine.AddParticipant(state, New Participant With {
            .Name = "ゴブリンB", .Initiative = 9, .HpCurrent = 0, .HpMax = 12,
            .StatusNote = "", .Memo = "敵", .IsEnemy = True}, 0)
        state.CurrentIndex = 1
        state.DiceLog.Add(New DiceLogEntry With {.Round = 1, .ActorName = "アリス(戦士)", .Text = "攻撃 1d20=17 命中、ダメージ 1d8+3=9"})
        state.DiceLog.Add(New DiceLogEntry With {.Round = 2, .ActorName = "ゴブリンA", .Text = "攻撃 1d20=5 外れ"})
        Return state
    End Function
End Module
