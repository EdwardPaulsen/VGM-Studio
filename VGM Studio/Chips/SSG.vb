'Software-Controlled Sound Generator (SSG) Simulator/Emulator
'for General Instruments AY-3-8910, Yamaha YM2149 and compatible chips
'Copyright © 2026 Paul Jensen

Public Class SSG

#Region "Constants"
    Public Const FNUM_BITS As Integer = 12
    Public Const FNUM_MAX As Integer = (1 << FNUM_BITS) - 1
#End Region

#Region "Shared Methods"
    Shared Function GetFNote(fnum As UInteger, sampleClockFreq As Single) As Single
        If fnum = 0 Then
            Return 0
        Else
            Return sampleClockFreq / (fnum / 2)
        End If
    End Function

    Shared Function GetEnvHz(fnum As UInteger, sampleClockFreq As Single) As Single
        If fnum = 0 Then
            Return 0
        Else
            Return sampleClockFreq / (16 * fnum)
        End If
    End Function
    Shared Function GetNormLevel(level As UInteger) As Single
        Dim idx As Integer =
            Math.Clamp(level, 0, 15)
        If level <> 0 Then
            idx = (idx * 2) + 1
        End If
        Return NormLevels(idx)
    End Function

#End Region

#Region "Enums"
    Public Enum ChipType As Integer
        AY8910
        AY8912
        AY8913
        AY8930
        YM2149
        YM3439
        YMZ284
        YMZ294
    End Enum

    Public Enum RegAddr As Byte
        FNumALo = &H0                   'Fine tune for melodic tone channel A
        FNumAHi = &H1                   'Coarse tune for melodic tone channel A
        FNumBLo = &H2                   'Fine tune for melodic tone channel B
        FNumBHi = &H3                   'Coarse tune for melodic tone channel B
        FNumCLo = &H4                   'Fine tune for melodic tone channel C
        FNumCHi = &H5                   'Coarse tune for melodic tone channel C
        NoiseFNum = &H6                 'Period for noise channel
        IO_Noise_Tone_Ctrl = &H7        'Enable I/O port A and/or B, noise and/or tone channel    
        Mode_LevelA = &H8               'Set attentuation mode (envelope or fixed) and level for tone channel A
        Mode_LevelB = &H9               'Set attentuation mode (envelope or fixed) and level for tone channel B
        Mode_LevelC = &HA               'Set attentuation mode (envelope or fixed) and level for tone channel A
        EnvFNumLo = &HB                 'Low bits of envelope period
        EnvFNumHi = &HC                 'High bits of envelope period
        EnvShape = &HD                  'Envelope shape
        IOAData = &HE                   'I/O port A data
        IOBData = &HF                   'I/O port B data
    End Enum

    Public Enum RegDataMask As Byte
        FNumLo = &B_11111111
        FNumHi = &B_00001111
        FNumNoise = &B_00011111

        IOCtrl = &B_11000000
        IOB = &B_10000000
        IOA = &B_01000000
        NoiseCtrl = &B_00111000
        NoiseC = &B_00100000
        NoiseB = &B_00010000
        NoiseA = &B_00001000
        ToneCtrl = &B_00000111
        ToneC = &B_00000100
        ToneB = &B_00000010
        ToneA = &B_00000001

        EnvMode = &B_00010000
        Level = &B_00001111

        EnvFNum = &B_11111111

        Cont = &B_00001000
        Att = &B_00000100
        Alt = &B_00000010
        Hold = &B_00000001

        IOData = &B_11111111
    End Enum

#End Region

#Region "Tables"

    Public Shared ReadOnly Levels As UShort() =
    {
        0, 44, 53, 62, 74, 88, 105, 125,
        149, 177, 210, 250, 297, 354, 420, 500,
        595, 707, 841, 1000, 1189, 1414, 1682, 2000,
        2378, 2828, 3364, 4000, 4757, 5657, 6727, 8000
    }

    Public Shared ReadOnly NormLevels As Single() =
    {
        0.000000, 0.003387, 0.004789, 0.006773,
        0.009578, 0.013545, 0.019156, 0.027091,
        0.038312, 0.054181, 0.076623, 0.108362,
        0.153247, 0.216724, 0.306494, 0.433449,
        0.515, 0.612988, 0.669, 0.728345,
        0.793, 0.865475, 0.905, 0.946,
        0.96, 0.975, 0.981, 0.988,
        0.991, 0.995, 0.9975, 1.0
    }

#End Region

#Region "Classes and Structures"
    Public Class SSGRegisters
        Public NoiseFNum As UInteger
        Public IOEnabled(1) As Boolean      'Active-low signal

        Public IOData(1) As Byte

        Public ReadOnly chip As Chip
        Sub New(ByRef chip As Chip)
            Me.chip = chip
        End Sub

    End Class

    Public Class SSGChannel
        Public Enabled As Boolean       'Active-low signal
        Public NoiseEnabled As Boolean  'Active-low signal
        Public EnvEnabled As Boolean    'Active-high signal

        Public FNum As UInteger
        Public Level As UInteger

        Private Counter As UInteger
        Private FlipFlop As UInteger

        Public Output As UInteger

        Public ReadOnly Property Index As Integer
        Public ReadOnly Property Chip As Chip
        Public Sub New(index As Integer, ByRef chip As Chip)
            Me.Index = index
            Me.Chip = chip

            Enabled = False
            NoiseEnabled = False
            EnvEnabled = False

            FNum = 0
            Level = 0

            Counter = 0
            FlipFlop = 0
            Output = 0
        End Sub

        Public Function Advance() As Boolean
            If FNum > 1 Then
                Counter += 1
                If Counter >= FNum Then
                    FlipFlop = FlipFlop Xor 1
                    'Reset counter
                    Counter -= FNum
                End If
            End If
            Return True
        End Function

        Public Sub CalculateOutput()
            Output = FlipFlop
        End Sub

    End Class

    Public Class SSGEnvelope
        Public FNum As UInteger
        ''' <summary>
        ''' Continue (enable).
        ''' </summary>
        Public Cnt As Boolean
        ''' <summary>
        ''' Attack (invert).
        ''' </summary>
        Public Att As Boolean
        ''' <summary>
        ''' Alternate (flip-flop).
        ''' </summary>
        Public Alt As Boolean
        ''' <summary>
        ''' Hold (disable looping).
        ''' </summary>
        Public Hld As Boolean

        Private Counter As UInteger
        Private Level As Integer
        Const LEVEL_MAX = 31
        Private Hold As Boolean
        Private Invert As Boolean

        Public ReadOnly Property Output As UInteger
            Get
                Return If(Invert, Level Xor LEVEL_MAX, Level)
            End Get
        End Property

        Sub New()
            Reset()
        End Sub

        Public Function Advance() As Boolean
            'Treat FNum 0 as 1
            If FNum = 0 Then FNum = 1

            'Increment counter
            Counter += 1
            If Counter < FNum Then
                Return False
            End If

            'Return if Hold is set
            If Hold Then
                Return False
            End If

            Level -= 1

            If Level < 0 Then
                If Cnt Then
                    Level = LEVEL_MAX
                    If Alt Then
                        Invert = Not Invert
                    End If
                    If Hld Then
                        Hold = True
                    End If
                Else
                    Level = 0
                    Invert = False
                    Hold = True
                End If
            End If

            Return True
        End Function

        Public Function Reset() As Boolean
            Level = LEVEL_MAX
            Hold = False
            Counter = 0
            Invert = Att

            Return True
        End Function

    End Class

#End Region

    Public MustInherit Class Chip : Inherits SSGChip
        Public MustOverride ReadOnly Property ChipType As ChipType

        Public Overrides ReadOnly Property InputClockDivider As Double
            Get
                Return 8
            End Get
        End Property

        Public Overrides ReadOnly Property SampleClockDivider As UInteger
            Get
                Return 1
            End Get
        End Property

        Public Overrides ReadOnly Property ToneChannelCount As UInteger
            Get
                Return 3
            End Get
        End Property
        Public Overrides ReadOnly Property NoiseChannelCount As UInteger
            Get
                Return 1
            End Get
        End Property

        Protected _Registers As SSGRegisters
        ''' <summary>
        ''' Global registers common to all SSG chips.
        ''' </summary>
        ''' <returns>An <c>SSGRegisters</c> structure.</returns>
        Public Property Registers As SSGRegisters
            Get
                Return _Registers
            End Get
            Protected Set(value As SSGRegisters)
                _Registers = value
            End Set
        End Property

        Protected _Channel As SSGChannel()
        Public Property Channel As SSGChannel()
            Get
                Return _Channel
            End Get
            Protected Set(value As SSGChannel())
                _Channel = value
            End Set
        End Property

        Protected _Noise As LinearFeedbackShiftRegister
        Public Property Noise As LinearFeedbackShiftRegister
            Get
                Return _Noise
            End Get
            Protected Set(value As LinearFeedbackShiftRegister)
                _Noise = value
            End Set
        End Property

        Protected _Envelope As SSGEnvelope
        Public Property Envelope As SSGEnvelope
            Get
                Return _Envelope
            End Get
            Protected Set(value As SSGEnvelope)
                _Envelope = value
            End Set
        End Property

#Region "Methods"
        Sub New(masterClockFreq As UInteger, extSampleClockFreq As UInteger, Optional highQuality As Boolean = False, Optional resample As Boolean = True, Optional filter As Boolean = True, Optional cutoff As Double = 27120)
            MyBase.New(masterClockFreq, extSampleClockFreq, highQuality, resample, filter, cutoff)

            Initialize()

            'Instantiate registers
            Registers = New SSGRegisters(Me)

            'Instantiate noise generator
            Noise = New LinearFeedbackShiftRegister(17, 1)

            'Instantiate envelope generator
            Envelope = New SSGEnvelope()

            'Instantiate channels
            ReDim Channel(ToneChannelCount - 1)
            For chIdx As Integer = 0 To ToneChannelCount - 1
                Channel(chIdx) = New SSGChannel(chIdx, Me)
            Next
        End Sub

        Public Overrides Sub Clock()
            For chIdx As Integer = 0 To Channel.GetUpperBound(0)
                Channel(chIdx).Advance()
            Next

            Const noiseClockDivider As ULong = 2
            Static noiseCycles As ULong = 0
            noiseCycles += 1
            If noiseCycles >= noiseClockDivider Then
                Noise.Advance()
                noiseCycles -= noiseClockDivider
            End If

            Envelope.Advance()
        End Sub

        Public Overrides Sub Reset()

        End Sub

        Public Function Read() As Byte
            Return 0
        End Function

        ''' <summary>
        ''' Writes a byte of data to a specified address
        ''' </summary>
        ''' <param name="addr">The address to write to.</param>
        ''' <param name="value">The data byte to write.</param>
        ''' <returns>Returns <c>True</c> upon success and <c>False</c> upon failure.</returns>
        Public Overridable Function Write(addr As RegAddr, value As UInteger) As Boolean
            Static IsPrevFNumWriteHi(2) As Boolean

            Select Case addr
                Case RegAddr.FNumALo, RegAddr.FNumBLo, RegAddr.FNumCLo
                    Dim chIdx As Integer =
                        addr \ 2
                    Dim ch As SSGChannel =
                        Channel(chIdx)
                    With ch
                        .FNum = (.FNum And &B_111100000000) Or value
                        RaiseEvent FNumLoChanged(ch, value)
                    End With
                    If Not IsPrevFNumWriteHi(chIdx) Then
                        RaiseEvent FNumChanged(ch)
                    End If
                    IsPrevFNumWriteHi(chIdx) = False
                Case RegAddr.FNumAHi, RegAddr.FNumBHi, RegAddr.FNumCHi
                    Dim chIdx As Integer =
                        (addr - 1) \ 2
                    value =
                        value And RegDataMask.FNumHi
                    Dim ch As SSGChannel =
                        Channel(chIdx)
                    With Channel(chIdx)
                        .FNum = (.FNum And &B_000011111111) Or (value << 8)
                    End With
                    RaiseEvent FNumHiChanged(ch, value)
                    RaiseEvent FNumChanged(ch)
                    IsPrevFNumWriteHi(chIdx) = True
                Case RegAddr.NoiseFNum
                    With Registers
                        .NoiseFNum = (value And RegDataMask.FNumNoise)
                    End With
                    RaiseEvent NoiseFNumChanged(Me)
                Case RegAddr.IO_Noise_Tone_Ctrl
                    Dim io As Byte =
                        value And RegDataMask.IOCtrl
                    With Registers
                        For ioIdx As Integer = 0 To 1
                            .IOEnabled(ioIdx) = (io >> ioIdx) = 0
                        Next
                    End With
                    Dim noise As Byte =
                        value And RegDataMask.NoiseCtrl
                    For chIdx As Integer = 0 To 2
                        Channel(chIdx).NoiseEnabled = (noise >> chIdx) = 0
                    Next
                    Dim tone As Byte =
                        value And RegDataMask.ToneCtrl
                    For chIdx As Integer = 0 To 2
                        Channel(chIdx).Enabled = (tone >> chIdx) = 0
                    Next
                    RaiseEvent IONoiseToneCtrlChanged(Me)
                Case RegAddr.Mode_LevelA, RegAddr.Mode_LevelB, RegAddr.Mode_LevelC
                    Dim chIdx As Integer =
                        addr And 3
                    Dim ch As SSGChannel =
                        Channel(chIdx)
                    With ch
                        .EnvEnabled = (value And RegDataMask.EnvMode) <> 0
                        .Level = value And RegDataMask.Level
                    End With
                    RaiseEvent ModeLevelChanged(ch)
                Case RegAddr.EnvFNumLo
                    With Envelope
                        .FNum = (.FNum And &H_FF00) Or value
                    End With
                    RaiseEvent EnvFNumLoChanged(Me, value)
                Case RegAddr.EnvFNumHi
                    With Envelope
                        .FNum = (.FNum And &H_00FF) Or (value << 8)
                    End With
                    RaiseEvent EnvFNumHiChanged(Me, value)
                Case RegAddr.EnvShape
                    With Envelope
                        .Cnt = (value And RegDataMask.Cont) <> 0
                        .Att = (value And RegDataMask.Att) <> 0
                        .Alt = (value And RegDataMask.Alt) <> 0
                        .Hld = (value And RegDataMask.Hold) <> 0
                        .Reset()
                    End With
                    RaiseEvent EnvShapeChanged(Me)
                Case RegAddr.IOAData
                    With Registers
                        .IOData(0) = value
                    End With
                    RaiseEvent IOADataChanged(Me)
                Case RegAddr.IOBData
                    With Registers
                        .IOData(1) = value
                    End With
                    RaiseEvent IOBDataChanged(Me)
                Case Else
                    Return False
            End Select

            Return True
        End Function

        Protected Overrides Sub CalculateOutput()
            Output = {0, 0}
            Dim chOutput As Single
            For chIdx As Integer = 0 To Channel.GetUpperBound(0)
                With Channel(chIdx)
                    .CalculateOutput()
                    chOutput = If(.Enabled, .Output, 0) Or If(.NoiseEnabled, Noise.Output, 0)
                    chOutput *= GetNormLevel(If(.EnvEnabled, Envelope.Output, .Level))
                    For spkIdx As Integer = 0 To 1
                        Output(spkIdx) += chOutput / 3 'Channel.Length
                    Next
                End With
            Next

            'Apply 5 Hz low-pass filter
            Static prevInput(1), prevOutput(1) As Single
            Const r As Single = 0.9993 'pole coefficient in radians (r = 1 - (2π * cuttoffInHz / sampleRate))
            For spkIdx As Integer = 0 To 1
                Dim input As Single =
                    Output(spkIdx)
                Output(spkIdx) = input - prevInput(spkIdx) + (r * prevOutput(spkIdx))
                prevInput(spkIdx) = input
                prevOutput(spkIdx) = Output(spkIdx)
            Next

        End Sub

#End Region

#Region "Events"

        Public Event FNumLoChanged(ByRef ch As SSGChannel, fnumLo As UInteger)
        Public Event FNumHiChanged(ByRef ch As SSGChannel, fnumHi As UInteger)
        Public Event FNumChanged(ByRef ch As SSGChannel)
        Public Event NoiseFNumChanged(ByRef chip As Chip)
        Public Event IONoiseToneCtrlChanged(ByRef chip As Chip)
        Public Event ModeLevelChanged(ByRef ch As SSGChannel)
        Public Event EnvFNumLoChanged(ByRef chip As Chip, fnumLo As UInteger)
        Public Event EnvFNumHiChanged(ByRef chip As Chip, fnumHi As UInteger)
        Public Event EnvShapeChanged(ByRef chip As Chip)
        Public Event IOADataChanged(ByRef chip As Chip)
        Public Event IOBDataChanged(ByRef chip As Chip)

#End Region

    End Class

End Class

Public Class AY8910

    Public Class Chip : Inherits SSG.Chip

        Public Overrides ReadOnly Property ChipType As SSG.ChipType
            Get
                Return SSG.ChipType.AY8910
            End Get
        End Property

        Public Overrides ReadOnly Property SpeakerCount As UInteger
            Get
                Return 1
            End Get
        End Property

        Sub New(masterClockFreq As UInteger, extSampleClockFreq As UInteger, Optional highQuality As Boolean = False, Optional resample As Boolean = True, Optional filter As Boolean = True, Optional cutoff As Double = 22050)
            MyBase.New(masterClockFreq, extSampleClockFreq, highQuality, resample, filter, cutoff)
        End Sub

    End Class

End Class

Public Class YM2149

    Public Class Chip : Inherits SSG.Chip

        Public Overrides ReadOnly Property ChipType As SSG.ChipType
            Get
                Return SSG.ChipType.YM2149
            End Get
        End Property

        Public Overrides ReadOnly Property SpeakerCount As UInteger
            Get
                Return 1
            End Get
        End Property

        Sub New(masterClockFreq As UInteger, extSampleClockFreq As UInteger, Optional highQuality As Boolean = False, Optional resample As Boolean = True, Optional filter As Boolean = True, Optional cutoff As Double = 22050)
            MyBase.New(masterClockFreq, extSampleClockFreq, highQuality, resample, filter, cutoff)
        End Sub

    End Class

End Class