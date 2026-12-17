Imports System.Collections.Generic

' 状態異常1件(有料版の残りラウンド自動カウントダウン用。無料版は状態異常メモ欄を使う)
Public Class StatusEffect
    Public Property Name As String = ""
    Public Property RemainingRounds As Integer
End Class

' 参加者/敵1人分
Public Class Participant
    Public Property Name As String = ""
    Public Property Initiative As Integer
    Public Property HpCurrent As Integer
    Public Property HpMax As Integer
    Public Property StatusNote As String = ""
    Public Property Memo As String = ""
    Public Property IsEnemy As Boolean
    ' 登録順(イニシアチブ同値時の安定ソート用)
    Public Property OrderIndex As Integer
    Public Property StatusEffects As New List(Of StatusEffect)()

    Public ReadOnly Property IsDown As Boolean
        Get
            Return HpCurrent <= 0
        End Get
    End Property
End Class

' ダイス結果の手入力ログ1件
Public Class DiceLogEntry
    Public Property Round As Integer = 1
    Public Property ActorName As String = ""
    Public Property Text As String = ""
End Class

' セッション進行状態(保存JSONの単位)
Public Class SessionState
    Public Property Title As String = "セッション"
    Public Property Round As Integer = 1
    Public Property CurrentIndex As Integer
    Public Property Participants As New List(Of Participant)()
    Public Property DiceLog As New List(Of DiceLogEntry)()
    Public Property Memo As String = ""
    ' ラウンド経過(例: ラウンド2開始)
    Public Property RoundLog As New List(Of String)()
End Class
