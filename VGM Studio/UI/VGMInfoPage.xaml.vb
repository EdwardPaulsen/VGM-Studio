Imports System.ComponentModel
Imports VGM_Studio.VGM

Class VGMInfoPage

    Public WithEvents ViewModel As InfoPageViewModel

    Public Sub New(fileName As String)

        ' This call is required by the designer.
        InitializeComponent()

        ' Add any initialization after the InitializeComponent() call.
        ViewModel = New InfoPageViewModel(fileName)
        DataContext = ViewModel

    End Sub

    Private Property HasBeenPopulated As Boolean = False

    Private Sub VGMInfoPage_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        If HasBeenPopulated Then Exit Sub

        ViewModel.BuildTextBlock()

        MainTextBlock.Inlines.AddRange(ViewModel.TextBlock.Inlines.ToArray)

        HasBeenPopulated = True
    End Sub

End Class

Public Class InfoPageViewModel
    Implements INotifyPropertyChanged

    Public Event PropertyChanged(sender As Object, e As PropertyChangedEventArgs) Implements INotifyPropertyChanged.PropertyChanged

    Public Sub NotifyPropertyChanged(<Runtime.CompilerServices.CallerMemberName> Optional ByVal propertyName As String = Nothing)
        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(propertyName))
    End Sub

    Public ReadOnly Property VGMFile As VGMFile

    Public Sub New(fileName As String)
        _VGMFile = New VGMFile(fileName)
    End Sub

    Private _TextBlock As TextBlock
    Public Property TextBlock As TextBlock
        Get
            Return _TextBlock
        End Get
        Private Set(value As TextBlock)
            _TextBlock = value
            NotifyPropertyChanged()
        End Set
    End Property

    Public Sub BuildTextBlock()
        Dim tb As New TextBlock
        Dim inl As InlineCollection =
            tb.Inlines
        Dim nl As Char = ControlChars.NewLine

        With VGMFile
            With .GD3Tag
                inl.Add(New Bold(New Run($"{ .TrackNameInEnglish}{If(.TrackNameInJapanese = "", "", $" ({ .TrackNameInJapanese})")}{nl}")))
                inl.Add(New Run($"from { .GameNameInEnglish}{If(.GameNameInJapanese = "", "", $" ({ .GameNameInJapanese})")} "))
                inl.Add(New Run($"for { .SystemNameInEnglish}{If(.SystemNameInJapanese = "", "", $" ({ .SystemNameInJapanese})")}{nl}"))
                inl.Add(New Run($"by { .OriginalAuthorNameInEnglish}{If(.OriginalAuthorNameInJapanese = "", "", $" ({ .OriginalAuthorNameInJapanese})")}{nl}"))
                inl.Add(New Run($"Released { .GameReleaseDate}{nl}"))
                inl.Add(New Run($"Converted by { .ConversionAuthorName}{nl}"))
                If .Notes <> "" Then
                    inl.Add(New Run($"Notes:{nl} { .Notes}{nl}"))
                End If
            End With

            inl.Add(New Run(nl))
            inl.Add(New Bold(New Run($"Sound chip(s) used:{nl}")))

            For Each chip In .Chips.Values
                inl.Add(New Run(chip.Description & {nl}))
            Next

            inl.Add(New Run(nl))
            inl.Add(New Bold(New Run($"Playback info:{nl}")))

            inl.Add(New Run($"{ .FileInfo.FullName}{nl}"))
            inl.Add(New Run($"VGM v{ .VersionMajor}.{ .VersionMinor}{nl}"))
            If .ExtraHeaderOffset <> 0 Then inl.Add(New Run($"Extra header @ 0x{ .ExtraHeaderOffset:X8}{nl}"))
            inl.Add(New Run($"Sampled @ { .Rate} Hz{nl}"))
            inl.Add(New Run($"{ .TotalSamples} total samples{nl}"))
            If .LoopSamples <> 0 Then inl.Add(New Run($"Loop @ 0x{ .LoopOffset:X8} ({ .LoopSamples} samples){nl}"))
            inl.Add(New Run($"Volume modifier = { .VolumeModifier }{nl}"))
            inl.Add(New Run($"Loop base = { .LoopBase }{nl}"))
            inl.Add(New Run($"Loop modifier = { .LoopModifier }{nl}"))

        End With

        TextBlock = tb

    End Sub

End Class


