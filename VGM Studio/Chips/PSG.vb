'PSG (Programmable Sound Generator) Simulator/Emulator
'for Texas Instruments SN76489 and compatible chips
'1999-2026 by Paul Jensen
'Portions based on:
'- MAME source code by MAME contributors
'- Findings by Maxim and others in the SMSPower! forums

Public Class PSG

#Region "Constants"
    Public Const fNumBitCount As UInteger = 10
    Public Const fNumMax As UInteger = (1 << fNumBitCount) - 1

    Public Const attenBitCount As UInteger = 4
    Public Const attenMax As UInteger = (1 << attenBitCount) - 1
#End Region

#Region "Tables"

    Public Shared ReadOnly AttenOutput As Single() =
        {1.0, 0.772, 0.622, 0.485, 0.382, 0.29, 0.229, 0.174, 0.132, 0.096, 0.072, 0.051, 0.034, 0.019, 0.009, 0.0, -1.059}

#End Region

#Region "Shared Methods"
    Shared Function GetFNote(fnum As UInteger, sampleClockFreq As Double) As Double
        'From the SN76489 datasheet, the output frequency of a tone channel is:
        'f = N / 32n (where N is the input clock frequency and n is the 10-bit fnum counter value)
        If fnum = 0 Then
            Return 0
        Else
            Return sampleClockFreq / fnum
        End If
    End Function
    Shared Function Parity(value As UShort) As UShort
        value = value Xor (value >> 8)
        value = value Xor (value >> 4)
        value = value Xor (value >> 2)
        value = value Xor (value >> 1)
        Return value And 1
    End Function

#End Region

#Region "Enums"
    Public Enum RegAddr As Byte
        Tone0Freq = 0
        Tone0Atten = 1
        Tone1Freq = 2
        Tone1Atten = 3
        Tone2Freq = 4
        Tone2Atten = 5
        NoiseControl = 6
        NoiseAtten = 7
    End Enum

    Public Enum RegMask As UInteger
        Latch = &B_10000000
        Channel = &B_01100000
        DataType = &B_00010000
        Addr = &B_01110000
        DataLo = &B_00001111
        DataHi = &B_00111111
        RegLo = &B_0000001111
        RegHi = &B_1111110000
        NoiseFB = &B_00000100
        NoiseRate = &B_00000011
    End Enum

    Public Enum ChValue As Byte
        Tone1 = &H0
        Tone2 = &H1
        Tone3 = &H2
        Noise = &H3
    End Enum

    Public Enum DataType As Byte
        FNum = &H0
        Atten = &H1
    End Enum

    Public Enum NoiseFB As Byte
        Periodic = &H0
        White = &H1
    End Enum

    Public Enum NoiseRate As Byte
        High = &H0
        Med = &H1
        Low = &H2
        Tone3 = &H3
    End Enum

#End Region

#Region "Classes and Structures"

    Public Class PSGRegisters

        Public NoiseFB As NoiseFB
        Public NoiseRate As NoiseRate

        Public ShiftMask As UShort
        Public TapBits As UShort
        Public ShiftWidth As UInteger
        Public Shift As UShort

        Public ReadOnly Property Chip As Chip
        Sub New(ByRef chip As Chip, Optional mask As UShort = &H8000, Optional tap As UShort = &H9, Optional width As UInteger = 16)
            Me.Chip = chip
            ShiftMask = mask
            TapBits = tap
            ShiftWidth = ShiftWidth
            Shift = mask
        End Sub

    End Class

    Public Class PSGChannel

        Public FNum As UInteger
        Public Atten As UInteger
        Public Counter As Integer
        Public Polarity As Integer
        Public Output As Integer

        Public ReadOnly Property Index As Integer
        Public ReadOnly Property Chip As Chip
        Public Sub New(index As Integer, ByRef chip As Chip)
            Me.Index = index
            Me.Chip = chip
            FNum = 0
            Atten = &HF
            Counter = 0
            Polarity = 1
            Output = 0
        End Sub

        Public Function Advance() As Boolean
            If FNum > 1 Then
                Counter -= 1
                If Counter <= 0 Then
                    Polarity = -Polarity
                    If Index = ChValue.Noise Then
                        'Shift noise output once every full period
                        If Polarity = 1 Then
                            With Chip.Registers
                                Dim FB As UShort
                                Select Case .NoiseFB
                                    Case NoiseFB.Periodic
                                        FB = .Shift And 1
                                    Case NoiseFB.White
                                        FB = Parity(.Shift And .TapBits)
                                End Select
                                .Shift >>= 1
                                .Shift = .Shift Or (FB << (.ShiftWidth - 1))
                            End With
                        End If
                    End If

                    'Reset counter
                    If Index = ChValue.Noise AndAlso Chip.Registers.NoiseRate = NoiseRate.Tone3 Then
                        Counter += Chip.Channel(ChValue.Tone3).FNum
                    Else
                        Counter += FNum
                    End If

                End If
            End If
            Return True
        End Function

        Public Sub CalculateOutput()
            If FNum <= 1 Then
                Output = 1
            Else
                If Index = ChValue.Noise Then
                    If Polarity = 1 Then
                        Output = Chip.Registers.Shift And 1
                    End If
                Else
                    Output = Polarity
                End If

            End If
        End Sub

    End Class

#End Region

    Public MustInherit Class Chip : Inherits PSGChip

        Public Overrides ReadOnly Property InputClockDivider As UInteger
            Get
                Return 16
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

        Protected _Registers As PSGRegisters
        ''' <summary>
        ''' Global registers common to all PSG chips.
        ''' </summary>
        ''' <returns>An <c>SSGRegisters</c> structure.</returns>
        Public Property Registers As PSGRegisters
            Get
                Return _Registers
            End Get
            Protected Set(value As PSGRegisters)
                _Registers = value
            End Set
        End Property

        Protected _Channel As PSGChannel()
        Public Property Channel As PSGChannel()
            Get
                Return _Channel
            End Get
            Protected Set(value As PSGChannel())
                _Channel = value
            End Set
        End Property

#Region "Methods"

        Sub New(masterClockFreq As UInteger, extSampleClockFreq As UInteger, Optional mask As UShort = &H8000, Optional tap As UShort = &H9, Optional width As UInteger = 16, Optional flags As Byte = 0, Optional resample As Boolean = True, Optional filter As Boolean = True, Optional cutoff As Double = 3390)
            MyBase.New(masterClockFreq, extSampleClockFreq, True, resample, filter, cutoff)

            Initialize()

            'Instantiate registers
            Registers = New PSGRegisters(Me, mask, tap, width)

            'Instantiate channels
            ReDim Channel(ToneChannelCount + NoiseChannelCount - 1)
            For chIdx As Integer = 0 To Channel.GetUpperBound(0)
                Channel(chIdx) = New PSGChannel(chIdx, Me)
            Next
        End Sub

        Public Overrides Function Advance(cycles As ULong) As Boolean
            Const toneCycleMax As ULong = 1
            Static toneCycles As ULong = 0

            For cycleIdx As ULong = 0 To cycles - 1
                toneCycles += 1
                If toneCycles >= toneCycleMax Then
                    'Advance the tone channels
                    For chIdx As Integer = 0 To Channel.GetUpperBound(0)
                        Channel(chIdx).Advance()
                    Next
                    toneCycles -= toneCycleMax
                End If
            Next

            Return True

            'For chIdx As Integer = 0 To Channel.GetUpperBound(0)
            '    Channel(chIdx).Advance()
            'Next
            'Return True
        End Function

        Public Overrides Function Reset() As Boolean
            Return False
        End Function

        Public Function Read() As Byte
            Return 0
        End Function

        Public Function Write(value As Byte) As Boolean
            'Get the latch bit (bit 7) from the value
            Dim latch As Boolean =
                (value And RegMask.Latch) <> 0
            Static addr As RegAddr
            Static chIdx As ChValue
            Static dataType As DataType
            Dim data As UInteger

            If latch Then 'If bit 7 (latch bit) is set
                'Get the channel, data type, and data from the value
                '(In this case, data is contained only in the lowest four bits)
                addr = (value And RegMask.Addr) >> 4
                chIdx = (value And RegMask.Channel) >> 5
                dataType = (value And RegMask.DataType) >> 4
                data = value And RegMask.DataLo
            End If

            Dim ch As PSGChannel =
                Channel(chIdx)

            With ch
                Select Case dataType
                    Case DataType.FNum
                        If chIdx = ChValue.Noise Then
                            Registers.NoiseFB = (data And RegMask.NoiseFB) >> 2
                            Registers.NoiseRate = data And RegMask.NoiseRate
                            .FNum =
                                If(Registers.NoiseRate = NoiseRate.Tone3,
                                    Channel(ChValue.Tone3).FNum,
                                    Math.Pow(2, Registers.NoiseRate) << 4)
                            Registers.Shift = Registers.ShiftMask
                            With Registers
                                RaiseEvent NoiseTypeChanged(Me)
                            End With
                        Else
                            Static LastFNumWriteWasLo(2) As Boolean
                            If latch Then 'Write Lo Bits
                                .FNum = (.FNum And RegMask.RegHi) Or data
                                RaiseEvent FNumLoChanged(ch, data)
                                If LastFNumWriteWasLo(chIdx) Then
                                    'RaiseEvent FNumChanged(ch)
                                End If
                                LastFNumWriteWasLo(chIdx) = True
                            Else 'Write Hi Bits
                                data = value And RegMask.DataHi
                                .FNum = (.FNum And RegMask.RegLo) Or (data << 4)
                                LastFNumWriteWasLo(chIdx) = False
                                RaiseEvent FNumHiChanged(ch, data)
                                RaiseEvent FNumChanged(ch)
                            End If
                        End If
                    Case DataType.Atten
                        .Atten = (.Atten And RegMask.RegHi) Or data
                        If chIdx = 3 Then   'Noise
                            RaiseEvent NoiseAttenChanged(ch)
                        Else
                            RaiseEvent ToneAttenChanged(ch)
                        End If
                End Select
            End With

            Return True
        End Function

        '9/23/2026: Added support for Game Gear Stereo
        Public ReadOnly LROutput(,) As Boolean = {{True, True}, {True, True}, {True, True}, {True, True}}

        Sub WriteGGStereo(data As Byte)
            For bitIdx As Integer = 0 To 7
                LROutput(bitIdx Mod 4, If(bitIdx < 3, 1, 0)) = ((data >> bitIdx) And 1) = 1
            Next
            RaiseEvent GGStereoChanged(Me)
        End Sub

#End Region

        Protected Overrides Sub CalculateOutput()
            Output = {0, 0}
            For chIdx As Integer = 0 To Channel.GetUpperBound(0)
                With Channel(chIdx)
                    .CalculateOutput()
                    For spkIdx As Integer = 0 To 1
                        If LROutput(chIdx, spkIdx) Then
                            Output(spkIdx) += .Output * AttenOutput(.Atten) * 0.25
                        End If
                    Next
                End With
            Next
        End Sub

#Region "Events"

        Public Event FNumLoChanged(ByRef ch As PSGChannel, fnumLo As Integer)
        Public Event FNumHiChanged(ByRef ch As PSGChannel, fnumHi As Integer)
        Public Event FNumChanged(ByRef ch As PSGChannel)
        Public Event ToneAttenChanged(ByRef ch As PSGChannel)
        Public Event NoiseTypeChanged(ByRef chip As Chip)
        Public Event NoiseAttenChanged(ByRef ch As PSGChannel)
        Public Event GGStereoChanged(ByRef chip As Chip)

#End Region

    End Class

End Class

Public Class SN76489

    Public Class Chip
        Inherits PSG.Chip
        Public Overrides ReadOnly Property SpeakerCount As UInteger
            Get
                Return 2
            End Get
        End Property

        Sub New(masterClockFreq As Integer, extSampleClockFreq As Integer, Optional mask As UShort = &H8000, Optional tap As Short = &H9, Optional width As Byte = 16, Optional flags As Byte = 0, Optional resample As Boolean = True, Optional filter As Boolean = True, Optional cutoff As Double = 27120)
            MyBase.New(masterClockFreq, extSampleClockFreq, mask, tap, width, flags, resample, filter, cutoff)
        End Sub

    End Class

End Class