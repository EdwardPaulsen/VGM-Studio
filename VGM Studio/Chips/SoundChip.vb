''' <summary>
''' This class contains properties and methods shared by all chips
''' </summary>
Public MustInherit Class SoundChip

#Region "Interfaces"
    Interface IPSGChip
        ''' <summary>
        ''' The maximum number of tone channels supported by the chip.
        ''' </summary>
        ''' <returns>The maximum number of tone channels supported by the chip.</returns>
        ReadOnly Property ToneChannelCount As UInteger
        ''' <summary>
        ''' The maximum number of noise channels supported by the chip.
        ''' </summary>
        ''' <returns>The maximum number of noise channels supported by the chip.</returns>
        ReadOnly Property NoiseChannelCount As UInteger
    End Interface

    Interface ISSGChip
        ''' <summary>
        ''' The maximum number of tone channels supported by the chip.
        ''' </summary>
        ''' <returns>The maximum number of tone channels supported by the chip.</returns>
        ReadOnly Property ToneChannelCount As UInteger
        ''' <summary>
        ''' The maximum number of noise channels supported by the chip.
        ''' </summary>
        ''' <returns>The maximum number of noise channels supported by the chip.</returns>
        ReadOnly Property NoiseChannelCount As UInteger
    End Interface

    Interface IFMChip
        ''' <summary>
        ''' The maximum number of FM channels supported by the chip.
        ''' </summary>
        ''' <returns>The maximum number of FM channels supported by the chip.</returns>
        ReadOnly Property FMChannelCount As UInteger
    End Interface

    Interface IPCMChip
        ''' <summary>
        ''' The maximum number of PCM channels supported by the chip.
        ''' </summary>
        ''' <returns>The maximum number of PCM channels supported by the chip.</returns>
        ReadOnly Property PCMChannelCount As UInteger
    End Interface

#End Region

#Region "Properties"

    Protected _InputClockFreq As UInteger
    ''' <summary>
    ''' Input clock frequency in Hz.
    ''' </summary>
    ''' <returns>The input clock frequency of the chip in Hz.</returns>
    Public Property InputClockFreq As UInteger
        Get
            Return _InputClockFreq
        End Get
        Protected Set(value As UInteger)
            _InputClockFreq = value
        End Set
    End Property

    ''' <summary>
    ''' Divides the input clock frequency to get the internal clock frequency of the chip.
    ''' </summary>
    ''' <returns>The divider for the input clock frequency.</returns>
    Public MustOverride ReadOnly Property InputClockDivider As UInteger

    Protected _ClockFreq As Double
    ''' <summary>
    ''' Internal clock frequency after division in Hz.
    ''' </summary>
    ''' <returns>The divided input clock frequency of the chip in Hz.</returns>
    Public Property ClockFreq As Double
        Get
            Return _ClockFreq
        End Get
        Protected Set(value As Double)
            _ClockFreq = value
        End Set
    End Property

    ''' <summary>
    ''' Divides the internal clock frequency to get the internal sample clock frequency of the chip.
    ''' This will vary depending on the chip type. For example, a PSG or SSG chip will use a divider of 1, while an FM chip will use a divider based on number of operators and channels.
    ''' </summary>
    ''' <returns>The divider for the internal clock frequency.</returns>
    Public MustOverride ReadOnly Property SampleClockDivider As UInteger

    Protected _SampleClockFreq As Double
    ''' <summary>
    ''' Internal sample clock frequency in Hz.
    ''' </summary>
    ''' <returns>The internal sampling frequency of the chip in Hz.</returns>
    Public Property SampleClockFreq As Double
        Get
            Return _SampleClockFreq
        End Get
        Protected Set(value As Double)
            _SampleClockFreq = value
        End Set
    End Property

    Protected _ExtSampleClockFreq As UInteger
    ''' <summary>
    ''' External sample clock frequency in Hz. Typical values are 44100 Hz or 48000 Hz.
    ''' </summary>
    ''' <returns>The external sampling rate of the chip in Hz.</returns>
    Public Property ExtSampleClockFreq As UInteger
        Get
            Return _ExtSampleClockFreq
        End Get
        Protected Set(value As UInteger)
            _ExtSampleClockFreq = value
        End Set
    End Property

    Protected _SampleClocksPerExtSample As Double
    ''' <summary>
    ''' Number of internal sample clocks per external sample in Hz.
    ''' </summary>
    ''' <returns>The number of internal sample clocks per external sample in Hz.</returns>
    Public Property SampleClocksPerExtSample As Double
        Get
            Return _SampleClocksPerExtSample
        End Get
        Protected Set(value As Double)
            _SampleClocksPerExtSample = value
        End Set
    End Property

    Protected _HighQuality As Boolean
    ''' <summary>
    ''' Generate highest quality output, ignoring limitations of original chip. 
    ''' </summary>
    ''' <returns><c>True</c> means high quality, <c>False</c> means faithful to original chip.</returns>
    Public Property HighQuality As Boolean
        Get
            Return _HighQuality
        End Get
        Protected Set(value As Boolean)
            _HighQuality = value
        End Set
    End Property

    Protected _Resample As Boolean
    ''' <summary>
    ''' Generate resampled output. 
    ''' </summary>
    ''' <returns><c>True</c> means output will be resampled, <c>False</c> means output will be raw.</returns>
    Public Property Resample As Boolean
        Get
            Return _Resample
        End Get
        Protected Set(value As Boolean)
            _Resample = value
        End Set
    End Property

    Protected _Filter As Boolean
    ''' <summary>
    ''' Use a low-pass filter on output. 
    ''' </summary>
    ''' <returns><c>True</c> means use a low-pass filter, <c>False</c> means don't use a filter.</returns>
    Public Property Filter As Boolean
        Get
            Return _Filter
        End Get
        Protected Set(value As Boolean)
            _Filter = value
        End Set
    End Property

    Protected _Cutoff As Double
    ''' <summary>
    ''' Frequency cutoff for low-pass filter in Hz. 
    ''' </summary>
    ''' <returns>A <c>Double</c> indicating the filter frequency in Hz.</returns>
    Public Property Cutoff As Double
        Get
            Return _Cutoff
        End Get
        Protected Set(value As Double)
            _Cutoff = value
        End Set
    End Property

    Protected WholeIntClocksPerExtClock As ULong
    Protected FractIntClocksPerExtClock As Double
    Protected ResampleRatio As Double
    Protected PrevSample As Double()
    Protected Sample As Double()

    Protected FilterAlpha As Double
    Protected FilterAlpha_i As Double

    Public MustOverride ReadOnly Property SpeakerCount As UInteger

    Protected PrevOutput As Single()

    Protected _Output As Single()
    Public Property Output As Single()
        Get
            Return _Output
        End Get
        Protected Set(value As Single())
            _Output = value
        End Set
    End Property

#End Region

#Region "Methods"

    ''' <summary>
    ''' Creates a new instance of a <c>SoundChip</c> object.
    ''' </summary>
    ''' <param name="masterClockFreq">The master clock frequency in Hz.</param>
    ''' <param name="extSampleClockFreq">The external sample frequency in Hz.</param>
    ''' <param name="highQuality">Render output in high quality (if available).</param>
    ''' <param name="resample">Resample the output to match the external sample frequency.</param>
    ''' <param name="filter">Use a low-pass filter on the output.</param>
    ''' <param name="cutoff">The cutoff frequency for the low-pass filter (Nyquist frequency is default).</param>
    ''' <remarks>Call this first in the constructor of derived classes and then immediately call <c>Initialize</c>.</remarks>
    Sub New(masterClockFreq As UInteger, extSampleClockFreq As UInteger, highQuality As Boolean, Optional resample As Boolean = True, Optional filter As Boolean = True, Optional cutoff As Double = 0)
        With Me
            .InputClockFreq = masterClockFreq
            .ExtSampleClockFreq = extSampleClockFreq
            .HighQuality = highQuality
            .Resample = resample
            .Filter = filter
            'Clamp filter cutoff value between 0 and the master clock frequency
            cutoff = Math.Clamp(cutoff, 0, masterClockFreq)
            'Set filter cutoff to the Nyquist frequency by default
            .Cutoff = If(cutoff <> 0, cutoff, extSampleClockFreq / 2)
        End With
    End Sub


    ''' <summary>
    ''' Initializes frequencies, the resampler, and the low-pass filter
    ''' </summary>
    ''' <remarks>Call this in the constructor of derived classes immediately after <c>Me.New</c>.</remarks>
    Protected Sub Initialize()
        'Initialize frequencies
        ClockFreq = InputClockFreq / InputClockDivider
        SampleClockFreq = ClockFreq / SampleClockDivider
        SampleClocksPerExtSample = SampleClockFreq / ExtSampleClockFreq

        If Resample Then
            InitializeResampler()
        End If

        If Filter Then
            InitializeFilter()
        End If

        ReDim PrevOutput(SpeakerCount - 1)
        ReDim Output(SpeakerCount - 1)
        For spkIdx = 0 To Output.GetUpperBound(0)
            PrevOutput(spkIdx) = 0
            Output(spkIdx) = 0
        Next
    End Sub

    ''' <summary>
    ''' Initializes the resampler.
    ''' </summary>
    Private Sub InitializeResampler()
        WholeIntClocksPerExtClock = Math.Floor(SampleClocksPerExtSample)
        FractIntClocksPerExtClock = SampleClocksPerExtSample - WholeIntClocksPerExtClock

        ResampleRatio = ExtSampleClockFreq / SampleClockFreq

        ReDim PrevSample(SpeakerCount - 1)
        ReDim Sample(SpeakerCount - 1)
    End Sub

    ''' <summary>
    ''' Initializes the low-pass filter.
    ''' </summary>
    Private Sub InitializeFilter()
        FilterAlpha = Resampler.GetFirstOrderIIRLowPassFilterAlpha(SampleClockFreq, Cutoff)
    End Sub

    Public MustOverride Function Advance(cycles As ULong) As Boolean
    Public MustOverride Function Reset() As Boolean

    Public Sub GenerateSamples(ByRef samples As Single(,))
        'Calculate how many raw samples to generate
        Dim outLen As Integer = samples.GetUpperBound(0) + 1
        'Store the raw sample length and keep the remainder between calls
        Static rawLen As Double = 0
        rawLen += outLen * SampleClocksPerExtSample

        Dim rawLenWhole As Integer = Math.Floor(rawLen)
        rawLen -= rawLenWhole

        'Do nothing if between raw samples
        If rawLenWhole = 0 Then
            Exit Sub
        End If

        'Generate raw samples
        Dim rawSamples(rawLenWhole - 1, samples.GetUpperBound(1)) As Single
        For smpIdx As Integer = 0 To rawSamples.GetUpperBound(0)
            CalculateOutput()
            For spkIdx As Integer = 0 To rawSamples.GetUpperBound(1)
                'This is a debug check to see if the output is non-zero. That is usually a sign that the chip is working correctly.
                If Output(spkIdx) <> 0 Then
                    Dim foo As Single = Output(spkIdx)
                End If
                rawSamples(smpIdx, spkIdx) = Output(spkIdx)
            Next
            Advance(SampleClockDivider)
        Next

        'Resample and/or filter the raw samples
        'TODO: Make this optional so that raw samples can be retrieved
        Dim upsample As Boolean =
            rawLen < outLen

        Static prevSample As Single() = {0, 0}

        If upsample Then
            'Resample before applying low pass filter
            Resampler.ApplyCubicResample(rawSamples, samples)
            'Low pass filter
            Resampler.ApplyFirstOrderIIRLowPassFilter(samples, prevSample, FilterAlpha)
        Else
            'Low pass filter
            Resampler.ApplyFirstOrderIIRLowPassFilter(rawSamples, prevSample, FilterAlpha)
            'Resample after applying low pass filter
            Resampler.ApplyCubicResample(rawSamples, samples)
        End If

    End Sub

    Protected MustOverride Sub CalculateOutput()

#End Region

End Class

Public MustInherit Class PSGChip : Inherits SoundChip : Implements IPSGChip
    Public MustOverride ReadOnly Property ToneChannelCount As UInteger Implements IPSGChip.ToneChannelCount
    Public MustOverride ReadOnly Property NoiseChannelCount As UInteger Implements IPSGChip.NoiseChannelCount

    Sub New(masterClockFreq As UInteger, extSampleClockFreq As UInteger, highQuality As Boolean, resample As Boolean, filter As Boolean, cutoff As Double)
        MyBase.New(masterClockFreq, extSampleClockFreq, highQuality, resample, filter, cutoff)
    End Sub

End Class

Public MustInherit Class SSGChip : Inherits SoundChip : Implements ISSGChip
    Public MustOverride ReadOnly Property ToneChannelCount As UInteger Implements ISSGChip.ToneChannelCount
    Public MustOverride ReadOnly Property NoiseChannelCount As UInteger Implements ISSGChip.NoiseChannelCount

    Sub New(masterClockFreq As UInteger, extSampleClockFreq As UInteger, highQuality As Boolean, resample As Boolean, filter As Boolean, cutoff As Double)
        MyBase.New(masterClockFreq, extSampleClockFreq, highQuality, resample, filter, cutoff)
    End Sub

End Class

Public MustInherit Class FMChip : Inherits SoundChip : Implements IFMChip
    Enum OpCountValue As UInteger
        Two = 2
        Four = 4
        Two_Or_Four = 6
    End Enum
    Public MustOverride ReadOnly Property OpCount As OpCountValue
    Public MustOverride ReadOnly Property FMChannelCount As UInteger Implements IFMChip.FMChannelCount
    Public Overridable ReadOnly Property SlotsPerSample As UInteger
        Get
            Return OpCount * FMChannelCount
        End Get
    End Property
    Public MustOverride ReadOnly Property CyclesPerSlot As UInteger
    Public Overrides ReadOnly Property SampleClockDivider As UInteger
        Get
            Return SlotsPerSample * CyclesPerSlot
        End Get
    End Property

    Sub New(masterClockFreq As UInteger, extSampleClockFreq As UInteger, highQuality As Boolean, resample As Boolean, filter As Boolean, cutoff As Double)
        MyBase.New(masterClockFreq, extSampleClockFreq, highQuality, resample, filter, cutoff)
    End Sub

End Class

Public MustInherit Class PCMChip : Inherits SoundChip : Implements IPCMChip
    Public MustOverride ReadOnly Property PCMChannelCount As UInteger Implements IPCMChip.PCMChannelCount
    Public MustOverride ReadOnly Property CyclesPerChannel As UInteger

    ''' <summary>
    ''' Creates a new instance of a <c>PCMChip</c> object.
    ''' </summary>
    ''' <param name="masterClockFreq">The master clock frequency in Hz.</param>
    ''' <param name="extSampleClockFreq">The external sample frequency in Hz.</param>
    ''' <param name="highQuality">Render output in high quality (if available).</param>
    ''' <param name="resample">Resample the output to match the external sample frequency.</param>
    ''' <param name="filter">Use a low-pass filter on the output.</param>
    ''' <param name="cutoff">The cutoff frequency for the low-pass filter (Nyquist frequency is default).</param>
    ''' <remarks>Call this first in the constructor of derived classes and then immediately call <c>InitializeFrequencies</c>.</remarks>
    Sub New(masterClockFreq As UInteger, extSampleClockFreq As UInteger, highQuality As Boolean, resample As Boolean, filter As Boolean, cutoff As Double)
        MyBase.New(masterClockFreq, extSampleClockFreq, highQuality, resample, filter, cutoff)
    End Sub

End Class

Public Class LinearFeedbackShiftRegister
    Private _Width As Byte
    Public Property Width As Byte
        Get
            Return _Width
        End Get
        Private Set(value As Byte)
            _Width = value
            ValueMask = (1 << Width) - 1
        End Set
    End Property

    Private _ValueMask As UInteger
    Public Property ValueMask As UInteger
        Get
            Return _ValueMask
        End Get
        Private Set(value As UInteger)
            _ValueMask = value
        End Set
    End Property

    Private _LFSRValue As UInteger
    Public Property LFSRValue As UInteger
        Get
            Return _LFSRValue And ValueMask
        End Get
        Private Set(value As UInteger)
            _LFSRValue = value
        End Set
    End Property

    Private _TapBits As Byte
    Public Property TapBits As Byte
        Get
            Return _TapBits
        End Get
        Set(value As Byte)
            _TapBits = value
        End Set
    End Property

    Private _FlipFlop As Boolean = False
    Public Property FlipFlop As Boolean
        Get
            Return _FlipFlop
        End Get
        Private Set(value As Boolean)
            _FlipFlop = value
        End Set
    End Property

    Public Property Period As UInteger

    Private Counter As UInteger

    Public ReadOnly Property Output As Byte
        Get
            Return LFSRValue And 1
        End Get
    End Property

    Sub New(width As Byte, initalValue As UInteger)
        With Me
            .Width = width
            .LFSRValue = initalValue
        End With
    End Sub

    ''' <summary>
    ''' Advances by one cycle.
    ''' </summary>
    Public Sub Advance()
        Counter += 1
        If Counter >= Period Then
            FlipFlop = Not FlipFlop
            If FlipFlop Then
                Dim fb As UInteger =
                    (LFSRValue Xor (LFSRValue >> 3)) And 1
                LFSRValue = (LFSRValue >> 1) Or (fb << (Width - 1))
            End If
            Counter = 0
        End If

    End Sub

End Class