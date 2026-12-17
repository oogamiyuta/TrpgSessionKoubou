Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text

' --selftest(無料版): ACCEPTANCE.md の共通・無料版項目を機械判定する。
Public Module SelfTestRunner
    Private _pass As Integer
    Private _fail As Integer
    Private ReadOnly _lines As New List(Of String)()

    Private Sub Check(name As String, ok As Boolean, detail As String)
        If ok Then _pass += 1 Else _fail += 1
        _lines.Add(If(ok, "PASS", "FAIL") & ": " & name & If(detail = "", "", " (" & detail & ")"))
    End Sub

    Private Function P(name As String, init As Integer, hp As Integer, hpMax As Integer) As Participant
        Return New Participant With {.Name = name, .Initiative = init, .HpCurrent = hp, .HpMax = hpMax}
    End Function

    Public Function Run(outDir As String) As Integer
        _pass = 0 : _fail = 0 : _lines.Clear()
        Try
            ' 1. イニシアチブ降順+同値安定
            Dim s As New SessionState()
            SessionEngine.AddParticipant(s, P("低", 5, 10, 10), 0)
            SessionEngine.AddParticipant(s, P("同値先", 15, 10, 10), 0)
            SessionEngine.AddParticipant(s, P("高", 20, 10, 10), 0)
            SessionEngine.AddParticipant(s, P("同値後", 15, 10, 10), 0)
            Dim order = String.Join(",", s.Participants.Select(Function(x) x.Name))
            Check("イニシアチブ降順ソート", order = "高,同値先,同値後,低", order)
            Check("同値時は登録順で安定", s.Participants(1).Name = "同値先" AndAlso s.Participants(2).Name = "同値後", "")

            ' 2/3. ターン・ラウンド進行
            s.CurrentIndex = 0 : s.Round = 1
            Dim up1 = SessionEngine.NextTurn(s)
            Check("次へで手番が進む", s.CurrentIndex = 1 AndAlso Not up1 AndAlso s.Round = 1, "")
            SessionEngine.NextTurn(s) : SessionEngine.NextTurn(s)
            Check("末尾まで進む", s.CurrentIndex = 3 AndAlso s.Round = 1, "")
            Dim up2 = SessionEngine.NextTurn(s)
            Check("末尾の次は先頭+ラウンド繰り上がり", s.CurrentIndex = 0 AndAlso s.Round = 2 AndAlso up2, "round=" & s.Round)
            Check("ラウンド経過が記録される", s.RoundLog.Contains("ラウンド2開始"), "")
            Dim down1 = SessionEngine.PrevTurn(s)
            Check("前へで前ラウンド末尾へ", s.CurrentIndex = 3 AndAlso s.Round = 1 AndAlso down1, "")
            s.CurrentIndex = 0 : s.Round = 1
            Dim down2 = SessionEngine.PrevTurn(s)
            Check("ラウンド1先頭の前へは末尾へ回りラウンド下限1", s.CurrentIndex = 3 AndAlso s.Round = 1 AndAlso Not down2, "")

            ' 4/5. HP増減と戦闘不能
            Dim hero = P("勇者", 10, 10, 20)
            Check("ダメージでHPが減る", SessionEngine.AdjustHp(hero, -6) = 4, "")
            Check("HP下限0", SessionEngine.AdjustHp(hero, -99) = 0, "")
            Check("HP0は戦闘不能", hero.IsDown, "")
            Check("回復でHPが増える", SessionEngine.AdjustHp(hero, 5) = 5 AndAlso Not hero.IsDown, "")
            Check("HP上限は最大値", SessionEngine.AdjustHp(hero, 99) = 20, "")

            ' 7. ダイスログ
            Dim s2 = TestDataFactory.SampleSession()
            Dim beforeCount = s2.DiceLog.Count
            Dim entry = SessionEngine.AddDiceLog(s2, "判定 1d100=42 成功")
            Check("ダイスログ手入力が記録される", s2.DiceLog.Count = beforeCount + 1 AndAlso entry.Text.Contains("42"), "")
            Check("ダイスログにラウンドと手番名が付く", entry.Round = 2 AndAlso entry.ActorName = "ゴブリンA", entry.ActorName)

            ' 6. JSONラウンドトリップ
            Dim json = JsonStore.SerializeSession(s2)
            Dim back = JsonStore.DeserializeSession(json)
            Check("JSON往復: タイトル/ラウンド/手番", back.Title = s2.Title AndAlso back.Round = s2.Round AndAlso back.CurrentIndex = s2.CurrentIndex, "")
            Check("JSON往復: 参加者数と順序", back.Participants.Count = 4 AndAlso
                  String.Join(",", back.Participants.Select(Function(x) x.Name)) =
                  String.Join(",", s2.Participants.Select(Function(x) x.Name)), "")
            Dim gob = back.Participants(1)
            Check("JSON往復: HP/状態異常メモ/メモ", gob.HpCurrent = 7 AndAlso gob.HpMax = 12 AndAlso
                  gob.StatusNote = "毒(残り2)" AndAlso gob.Memo = "敵" AndAlso gob.IsEnemy, "")
            Check("JSON往復: ダイスログ/メモ/ラウンド経過", back.DiceLog.Count = s2.DiceLog.Count AndAlso
                  back.Memo = s2.Memo AndAlso back.RoundLog.SequenceEqual(s2.RoundLog), "")
            Check("JSON往復: 再シリアライズ一致", JsonStore.SerializeSession(back) = json, "")

            ' ファイル保存/読込
            Directory.CreateDirectory(outDir)
            Dim path = IO.Path.Combine(outDir, "session-roundtrip.json")
            JsonStore.SaveSession(path, s2)
            Dim loaded = JsonStore.LoadSession(path)
            Check("ファイル保存/読込一致", loaded.Title = s2.Title AndAlso loaded.Participants.Count = 4, "")

            ' 9. 無料版上限8人の境界
            Dim s3 As New SessionState()
            Dim allOk = True
            For i = 1 To 8
                If Not SessionEngine.AddParticipant(s3, P("参加者" & i, i, 10, 10), SessionEngine.FreeMaxParticipants) Then allOk = False
            Next
            Check("無料版8人目まで登録できる", allOk AndAlso s3.Participants.Count = 8, s3.Participants.Count & "人")
            Dim ninth = SessionEngine.AddParticipant(s3, P("9人目", 99, 10, 10), SessionEngine.FreeMaxParticipants)
            Check("無料版9人目は拒否され8人のまま", Not ninth AndAlso s3.Participants.Count = 8, "")

            ' 8. 0人でも例外なし
            Dim empty As New SessionState()
            Check("参加者0人でも進行で例外なし",
                  Not SessionEngine.NextTurn(empty) AndAlso Not SessionEngine.PrevTurn(empty) AndAlso
                  SessionEngine.CurrentParticipant(empty) Is Nothing, "")
            ' 自社広告バナー: 項目検証
            Dim adItems = HouseAds.CommonItems()
            Check("自社広告: 共通項目が1件以上", adItems.Count >= 1, adItems.Count & "件")
            Check("自社広告: 全項目がhttpsで文面あり", HouseAds.Validate(adItems).Count = 0,
                  String.Join(";", HouseAds.Validate(adItems)))
            Check("自社広告: 空リストはエラー",
                  HouseAds.Validate(New List(Of HouseAdItem)()).Count = 1, "")
            Check("自社広告: http URLはエラー",
                  HouseAds.Validate(New List(Of HouseAdItem) From {
                      New HouseAdItem("x", "http://example.com/")}).Count = 1, "")
        Catch ex As Exception
            Check("例外なし", False, ex.Message)
        End Try

        _lines.Insert(0, "TRPGセッション進行工房(無料版) selftest: " & _pass & "/" & (_pass + _fail) & " 合格")
        Try
            Directory.CreateDirectory(outDir)
            File.WriteAllLines(Path.Combine(outDir, "selftest-report.txt"), _lines, New UTF8Encoding(False))
        Catch
        End Try
        For Each line In _lines
            Console.WriteLine(line)
        Next
        Return If(_fail = 0, 0, 1)
    End Function
End Module
