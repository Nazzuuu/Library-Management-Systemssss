Imports System.Data
Imports System.Runtime.CompilerServices

Public Class GridPager

    Private Shared ReadOnly Registry As New ConditionalWeakTable(Of DataGridView, GridPager)

    Private ReadOnly _grid As DataGridView
    Private ReadOnly _pageSize As Integer
    Private ReadOnly _panel As Panel
    Private ReadOnly _btnPrev As Button
    Private ReadOnly _btnNext As Button
    Private ReadOnly _lbl As Label
    Private ReadOnly PinkColor As Color = Color.FromArgb(207, 58, 109)

    Private _source As DataTable
    Private _view As DataView
    Private _page As Integer = 0

    Public Property AfterBind As Action

    Public Sub New(grid As DataGridView, Optional pageSize As Integer = 10)
        _grid = grid
        _pageSize = pageSize

        Const barH As Integer = 34
        Dim host As Control = grid.Parent

        grid.Height -= barH

        _panel = New Panel()
        _panel.Left = grid.Left
        _panel.Top = grid.Bottom + 3
        _panel.Width = grid.Width
        _panel.Height = barH - 4
        _panel.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
        _panel.BackColor = Color.Transparent

        _lbl = New Label()
        _lbl.Dock = DockStyle.Fill
        _lbl.TextAlign = ContentAlignment.MiddleCenter
        _lbl.Font = New Font("Tahoma", 9.75F, FontStyle.Bold)
        _lbl.ForeColor = PinkColor
        _lbl.BackColor = Color.Transparent

        _btnPrev = MakeButton("< Prev", DockStyle.Left)
        _btnNext = MakeButton("Next >", DockStyle.Right)

        _panel.Controls.Add(_lbl)
        _panel.Controls.Add(_btnPrev)
        _panel.Controls.Add(_btnNext)
        host.Controls.Add(_panel)
        _panel.BringToFront()

        AddHandler _btnPrev.Click, Sub() GoToPage(_page - 1)
        AddHandler _btnNext.Click, Sub() GoToPage(_page + 1)

        Registry.Remove(grid)
        Registry.Add(grid, Me)
    End Sub

    Private Function MakeButton(text As String, dockSide As DockStyle) As Button
        Dim b As New Button()
        b.Text = text
        b.Dock = dockSide
        b.Width = 90
        b.FlatStyle = FlatStyle.Flat
        b.FlatAppearance.BorderColor = PinkColor
        b.FlatAppearance.BorderSize = 1
        b.Font = New Font("Tahoma", 9.75F, FontStyle.Bold)
        b.ForeColor = PinkColor
        b.BackColor = Color.White
        b.Cursor = Cursors.Hand
        Return b
    End Function



    Public Shared Function Paginate(grid As DataGridView, dt As DataTable, Optional pageSize As Integer = 10) As DataTable
        If grid Is Nothing OrElse dt Is Nothing Then Return dt

        Dim p As GridPager = Nothing
        If Not Registry.TryGetValue(grid, p) Then Return dt

        p.SetData(dt, True)
        Return p.BuildPage()
    End Function

    Public Shared Sub SearchGrid(grid As DataGridView, text As String, ParamArray columns() As String)
        Dim p As GridPager = Nothing
        If Registry.TryGetValue(grid, p) Then p.Search(text, columns)
    End Sub




    Public Sub SetSource(dt As DataTable, Optional keepPage As Boolean = False)
        SetData(dt, keepPage)
        Render()
    End Sub

    Private Sub SetData(dt As DataTable, keepPage As Boolean)
        Dim oldFilter As String = If(_view IsNot Nothing, _view.RowFilter, "")

        _source = dt
        _view = New DataView(dt)

        Try
            _view.RowFilter = oldFilter
        Catch
            _view.RowFilter = ""
        End Try

        If Not keepPage Then _page = 0
    End Sub

    Public Sub Search(text As String, ParamArray columns() As String)
        If _source Is Nothing Then Return

        Dim t As String = text.Trim().Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]")

        If t = "" Then
            _view.RowFilter = ""
        Else
            Dim cols As New List(Of String)
            If columns Is Nothing OrElse columns.Length = 0 Then
                For Each c As DataColumn In _source.Columns
                    cols.Add(c.ColumnName)
                Next
            Else
                cols.AddRange(columns)
            End If

            Dim parts As New List(Of String)
            For Each c In cols
                parts.Add($"Convert([{c}], 'System.String') LIKE '%{t}%'")
            Next

            _view.RowFilter = String.Join(" OR ", parts)
        End If

        _page = 0
        Render()
    End Sub

    Private Sub GoToPage(p As Integer)
        _page = p
        Render()
    End Sub


    Private Function BuildPage() As DataTable
        Dim total As Integer = _view.Count
        Dim pages As Integer = Math.Max(1, CInt(Math.Ceiling(total / CDbl(_pageSize))))

        If _page > pages - 1 Then _page = pages - 1
        If _page < 0 Then _page = 0

        Dim pageTable As DataTable = _source.Clone()
        pageTable.BeginLoadData()

        Dim startIdx As Integer = _page * _pageSize
        Dim endIdx As Integer = Math.Min(total, startIdx + _pageSize) - 1

        For i As Integer = startIdx To endIdx
            pageTable.ImportRow(_view(i).Row)
        Next

        pageTable.EndLoadData()

        _lbl.Text = $"Page {_page + 1} of {pages}   ({total} records)"
        _btnPrev.Enabled = (_page > 0)
        _btnNext.Enabled = (_page < pages - 1)

        Return pageTable
    End Function


    Private Sub Render()
        If _source Is Nothing Then Return

        _grid.DataSource = BuildPage()
        _grid.ClearSelection()
        _grid.CurrentCell = Nothing

        If AfterBind IsNot Nothing Then AfterBind.Invoke()
    End Sub

End Class