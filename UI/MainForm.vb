Imports System
Imports System.Drawing
Imports System.IO
Imports System.Windows.Forms

' 無料版画面: 参加者/敵の登録(8人まで)、イニシアチブ順、ターン/ラウンド進行、
' HP増減、ダイス結果の手入力ログ、セッションメモ、保存JSON。外部送信なし。
' 本ツールはココフォリア公式とは無関係の非公式ツールです。
Public Class MainForm
    Inherits Form

    Private _state As New SessionState()
    Private ReadOnly _list As New ListView()
    Private ReadOnly _roundLabel As New Label()
    Private ReadOnly _status As New Label()
    Private ReadOnly _titleBox As New TextBox()
    Private ReadOnly _nameBox As New TextBox()
    Private ReadOnly _initNum As New NumericUpDown()
    Private ReadOnly _hpCurNum As New NumericUpDown()
    Private ReadOnly _hpMaxNum As New NumericUpDown()
    Private ReadOnly _statusBox As New TextBox()
    Private ReadOnly _memoBox As New TextBox()
    Private ReadOnly _enemyCheck As New CheckBox()
    Private ReadOnly _hpAmount As New NumericUpDown()
    Private ReadOnly _diceBox As New TextBox()
    Private ReadOnly _diceList As New ListBox()
    Private ReadOnly _sessionMemo As New TextBox()

    Public Sub New()
        Text = "TRPGセッション進行工房(無料版)"
        Width = 1180
        Height = 800
        MinimumSize = New Size(920, 620)
        StartPosition = FormStartPosition.CenterScreen
        Font = New Font("Yu Gothic UI", 9.5F)

        Dim note As New Label With {
            .Text = "GM向け進行補助です(ココフォリア公式とは無関係の非公式ツール)。無料版は参加者8人まで。完全ローカル動作です。",
            .Dock = DockStyle.Top, .Height = 34, .Padding = New Padding(8, 6, 8, 0)}

        Dim toolbar As New FlowLayoutPanel With {.Dock = DockStyle.Top, .Height = 44, .Padding = New Padding(6)}
        toolbar.Controls.Add(New Label With {.Text = "タイトル:", .Width = 58, .Height = 30, .TextAlign = ContentAlignment.MiddleRight})
        _titleBox.Width = 140 : _titleBox.Height = 30 : _titleBox.Text = _state.Title
        AddHandler _titleBox.TextChanged, Sub(s, e) _state.Title = _titleBox.Text
        toolbar.Controls.Add(_titleBox)
        _roundLabel.Width = 110 : _roundLabel.Height = 30
        _roundLabel.Font = New Font("Yu Gothic UI", 12.0F, FontStyle.Bold)
        _roundLabel.TextAlign = ContentAlignment.MiddleCenter
        Dim prevButton As New Button With {.Text = "前へ", .Width = 80, .Height = 32}
        AddHandler prevButton.Click, Sub(s, e)
                                         SessionEngine.PrevTurn(_state)
                                         RefreshView()
                                     End Sub
        Dim nextButton As New Button With {.Text = "次へ", .Width = 80, .Height = 32}
        AddHandler nextButton.Click, Sub(s, e)
                                         SessionEngine.NextTurn(_state)
                                         RefreshView()
                                     End Sub
        Dim saveButton As New Button With {.Text = "保存(JSON)", .Width = 110, .Height = 32}
        AddHandler saveButton.Click, Sub(s, e) SaveJson()
        Dim loadButton As New Button With {.Text = "読込(JSON)", .Width = 110, .Height = 32}
        AddHandler loadButton.Click, Sub(s, e) LoadJson()
        Dim sampleButton As New Button With {.Text = "サンプル入力", .Width = 110, .Height = 32}
        AddHandler sampleButton.Click, Sub(s, e) LoadDemo()
        toolbar.Controls.AddRange({prevButton, _roundLabel, nextButton, saveButton, loadButton, sampleButton})

        _status.Dock = DockStyle.Bottom
        _status.Height = 28
        _status.Padding = New Padding(8, 4, 8, 0)

        Dim split As New SplitContainer With {.Dock = DockStyle.Fill, .Orientation = Orientation.Vertical}
        Dim leftPanel As New Panel With {.Dock = DockStyle.Fill}
        Dim listLabel As New Label With {.Text = "イニシアチブ順(黄色が現在の手番、HP0は戦闘不能)", .Dock = DockStyle.Top, .Height = 24}
        _list.Dock = DockStyle.Fill
        _list.View = View.Details
        _list.FullRowSelect = True
        _list.Columns.Add("順", 40)
        _list.Columns.Add("名前", 170)
        _list.Columns.Add("イニシアチブ", 90)
        _list.Columns.Add("HP", 90)
        _list.Columns.Add("状態異常", 130)
        _list.Columns.Add("メモ", 160)
        leftPanel.Controls.Add(_list)
        leftPanel.Controls.Add(listLabel)
        split.Panel1.Controls.Add(leftPanel)

        Dim right As New FlowLayoutPanel With {
            .Dock = DockStyle.Fill, .FlowDirection = FlowDirection.TopDown,
            .WrapContents = False, .AutoScroll = True, .Padding = New Padding(6)}
        right.Controls.Add(BuildRegisterGroup())
        right.Controls.Add(BuildHpGroup())
        right.Controls.Add(BuildDiceGroup())
        right.Controls.Add(BuildMemoGroup())
        split.Panel2.Controls.Add(right)

        Dim adItems = HouseAds.CommonItems()
        adItems.Insert(0, New HouseAdItem("有料版では参加者無制限・敵テンプレート・Markdown記録・状態異常カウントダウンが使えます(980円・買い切り・広告なし) BOOTHで見る", "https://yuta-vtuber.booth.pm/"))
        Dim adBanner As New HouseAdBanner(adItems)
        Controls.Add(split)
        Controls.Add(_status)
        Controls.Add(adBanner)
        Controls.Add(toolbar)
        Controls.Add(note)
        AddHandler Shown, Sub(s, e) split.SplitterDistance = 650
        RefreshView()
    End Sub

    Private Function Labeled(label As String, control As Control, labelWidth As Integer) As FlowLayoutPanel
        Dim row As New FlowLayoutPanel With {.Width = 365, .Height = 34, .Margin = New Padding(2)}
        row.Controls.Add(New Label With {.Text = label, .Width = labelWidth, .Height = 28, .TextAlign = ContentAlignment.MiddleRight})
        control.Height = 28
        row.Controls.Add(control)
        Return row
    End Function

    Private Function BuildRegisterGroup() As GroupBox
        Dim g As New GroupBox With {.Text = "参加者/敵の登録(無料版は8人まで)", .Width = 385, .Height = 300}
        Dim flow As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.TopDown, .WrapContents = False, .Padding = New Padding(6)}
        _nameBox.Width = 215
        _initNum.Minimum = -20 : _initNum.Maximum = 99 : _initNum.Value = 10 : _initNum.Width = 80
        _hpCurNum.Minimum = 0 : _hpCurNum.Maximum = 9999 : _hpCurNum.Value = 10 : _hpCurNum.Width = 80
        _hpMaxNum.Minimum = 0 : _hpMaxNum.Maximum = 9999 : _hpMaxNum.Value = 10 : _hpMaxNum.Width = 80
        _statusBox.Width = 215
        _memoBox.Width = 215
        _enemyCheck.Text = "敵として登録"
        _enemyCheck.Width = 125 : _enemyCheck.Height = 28
        flow.Controls.Add(Labeled("名前:", _nameBox, 90))
        flow.Controls.Add(Labeled("イニシアチブ:", _initNum, 90))
        flow.Controls.Add(Labeled("HP現在:", _hpCurNum, 90))
        flow.Controls.Add(Labeled("HP最大:", _hpMaxNum, 90))
        flow.Controls.Add(Labeled("状態異常メモ:", _statusBox, 90))
        flow.Controls.Add(Labeled("メモ:", _memoBox, 90))
        Dim buttons As New FlowLayoutPanel With {.Width = 365, .Height = 38}
        Dim addButton As New Button With {.Text = "登録する", .Width = 105, .Height = 32}
        AddHandler addButton.Click, Sub(s, e) AddParticipant()
        Dim delButton As New Button With {.Text = "選択を削除", .Width = 105, .Height = 32}
        AddHandler delButton.Click, Sub(s, e) DeleteSelected()
        buttons.Controls.AddRange({_enemyCheck, addButton, delButton})
        flow.Controls.Add(buttons)
        g.Controls.Add(flow)
        Return g
    End Function

    Private Function BuildHpGroup() As GroupBox
        Dim g As New GroupBox With {.Text = "HP増減(選択中の参加者)", .Width = 385, .Height = 78}
        Dim flow As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(6)}
        _hpAmount.Minimum = 0 : _hpAmount.Maximum = 9999 : _hpAmount.Value = 5 : _hpAmount.Width = 80 : _hpAmount.Height = 32
        Dim dmg As New Button With {.Text = "ダメージ", .Width = 100, .Height = 32}
        AddHandler dmg.Click, Sub(s, e) ChangeHp(-CInt(_hpAmount.Value))
        Dim heal As New Button With {.Text = "回復", .Width = 100, .Height = 32}
        AddHandler heal.Click, Sub(s, e) ChangeHp(CInt(_hpAmount.Value))
        flow.Controls.AddRange({New Label With {.Text = "量:", .Width = 36, .Height = 32, .TextAlign = ContentAlignment.MiddleRight}, _hpAmount, dmg, heal})
        g.Controls.Add(flow)
        Return g
    End Function

    Private Function BuildDiceGroup() As GroupBox
        Dim g As New GroupBox With {.Text = "ダイス結果の手入力ログ", .Width = 385, .Height = 190}
        Dim flow As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.TopDown, .WrapContents = False, .Padding = New Padding(6)}
        _diceBox.Width = 250
        Dim row As New FlowLayoutPanel With {.Width = 365, .Height = 38}
        Dim addDice As New Button With {.Text = "記録", .Width = 80, .Height = 32}
        AddHandler addDice.Click, Sub(s, e)
                                       If _diceBox.Text.Trim() = "" Then Return
                                       SessionEngine.AddDiceLog(_state, _diceBox.Text.Trim())
                                       _diceBox.Clear()
                                       RefreshView()
                                   End Sub
        row.Controls.AddRange({_diceBox, addDice})
        _diceList.Width = 365 : _diceList.Height = 120
        flow.Controls.Add(row)
        flow.Controls.Add(_diceList)
        g.Controls.Add(flow)
        Return g
    End Function

    Private Function BuildMemoGroup() As GroupBox
        Dim g As New GroupBox With {.Text = "セッションメモ", .Width = 385, .Height = 140}
        _sessionMemo.Dock = DockStyle.Fill
        _sessionMemo.Multiline = True
        _sessionMemo.ScrollBars = ScrollBars.Vertical
        AddHandler _sessionMemo.TextChanged, Sub(s, e) _state.Memo = _sessionMemo.Text
        g.Controls.Add(_sessionMemo)
        Return g
    End Function

    Public Sub LoadDemo()
        _state = TestDataFactory.SampleSession()
        _titleBox.Text = _state.Title
        _sessionMemo.Text = _state.Memo
        RefreshView()
    End Sub

    Private Function Selected() As Participant
        If _list.SelectedIndices.Count = 0 Then Return SessionEngine.CurrentParticipant(_state)
        Dim i = _list.SelectedIndices(0)
        If i < 0 OrElse i >= _state.Participants.Count Then Return Nothing
        Return _state.Participants(i)
    End Function

    Private Sub AddParticipant()
        If _nameBox.Text.Trim() = "" Then
            _status.Text = "名前を入力してください。"
            Return
        End If
        Dim p As New Participant With {
            .Name = _nameBox.Text.Trim(), .Initiative = CInt(_initNum.Value),
            .HpCurrent = CInt(_hpCurNum.Value), .HpMax = CInt(_hpMaxNum.Value),
            .StatusNote = _statusBox.Text.Trim(), .Memo = _memoBox.Text.Trim(),
            .IsEnemy = _enemyCheck.Checked}
        If SessionEngine.AddParticipant(_state, p, SessionEngine.FreeMaxParticipants) Then
            _status.Text = p.Name & " を登録しました。"
            _nameBox.Clear() : _statusBox.Clear() : _memoBox.Clear()
        Else
            _status.Text = "無料版は参加者8人までです。有料版では無制限に登録できます。"
        End If
        RefreshView()
    End Sub

    Private Sub DeleteSelected()
        Dim p = Selected()
        If p Is Nothing Then Return
        _state.Participants.Remove(p)
        If _state.CurrentIndex >= _state.Participants.Count Then _state.CurrentIndex = Math.Max(0, _state.Participants.Count - 1)
        _status.Text = p.Name & " を削除しました。"
        RefreshView()
    End Sub

    Private Sub ChangeHp(delta As Integer)
        Dim p = Selected()
        If p Is Nothing Then
            _status.Text = "対象の参加者を選択してください。"
            Return
        End If
        SessionEngine.AdjustHp(p, delta)
        _status.Text = p.Name & " のHPは " & p.HpCurrent & "/" & p.HpMax & If(p.IsDown, "(戦闘不能)", "") & " です。"
        RefreshView()
    End Sub

    Private Sub SaveJson()
        Using dlg As New SaveFileDialog With {.Filter = "JSONファイル (*.json)|*.json", .FileName = "session.json"}
            If dlg.ShowDialog() <> DialogResult.OK Then Return
            Try
                JsonStore.SaveSession(dlg.FileName, _state)
                _status.Text = "保存しました: " & dlg.FileName
            Catch ex As Exception
                _status.Text = "保存に失敗しました: " & ex.Message
            End Try
        End Using
    End Sub

    Private Sub LoadJson()
        Using dlg As New OpenFileDialog With {.Filter = "JSONファイル (*.json)|*.json"}
            If dlg.ShowDialog() <> DialogResult.OK Then Return
            Try
                _state = JsonStore.LoadSession(dlg.FileName)
                _titleBox.Text = _state.Title
                _sessionMemo.Text = _state.Memo
                _status.Text = "読み込みました: " & dlg.FileName
            Catch ex As Exception
                _status.Text = "読み込みに失敗しました: " & ex.Message
            End Try
        End Using
        RefreshView()
    End Sub

    Private Sub RefreshView()
        _roundLabel.Text = "ラウンド " & _state.Round
        _list.Items.Clear()
        For i = 0 To _state.Participants.Count - 1
            Dim p = _state.Participants(i)
            Dim item As New ListViewItem((i + 1).ToString())
            item.SubItems.Add(p.Name & If(p.IsEnemy, "(敵)", ""))
            item.SubItems.Add(p.Initiative.ToString())
            item.SubItems.Add(p.HpCurrent & " / " & p.HpMax)
            item.SubItems.Add(If(p.IsDown, "戦闘不能", p.StatusNote))
            item.SubItems.Add(p.Memo)
            If i = _state.CurrentIndex Then
                item.BackColor = Color.LightYellow
                item.Font = New Font(Font, FontStyle.Bold)
            End If
            If p.IsDown Then item.ForeColor = Color.DarkRed
            _list.Items.Add(item)
        Next
        _diceList.Items.Clear()
        For Each d In _state.DiceLog
            _diceList.Items.Add("R" & d.Round & " " & d.ActorName & ": " & d.Text)
        Next
        Dim current = SessionEngine.CurrentParticipant(_state)
        _status.Text = "参加者 " & _state.Participants.Count & "/8人 / 現在の手番: " &
                       If(current Is Nothing, "(なし)", current.Name) & " / ラウンド " & _state.Round
    End Sub
End Class
