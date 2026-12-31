Public Class Resampler

    Shared Sub ApplyFirstOrderIIRLowPassFilter(ByRef samples As Single(,), ByRef prevSample As Single(), alpha As Double)
        For smpIdx As Integer = 0 To samples.GetUpperBound(0)
            For spkIdx As Integer = 0 To samples.GetUpperBound(1)
                samples(smpIdx, spkIdx) = (alpha * samples(smpIdx, spkIdx)) + ((1 - alpha) * prevSample(spkIdx))
                prevSample(spkIdx) = samples(smpIdx, spkIdx)
            Next
        Next
    End Sub

    Shared Sub ApplyFirstOrderIIRLowPassFilter(ByRef samples As Single(,), ByRef prevSample As Single(), sampleRate As Double, cutoff As Double)
        Dim alpha As Double =
            GetFirstOrderIIRLowPassFilterAlpha(sampleRate, cutoff)
        ApplyFirstOrderIIRLowPassFilter(samples, prevSample, alpha)
    End Sub

    Shared Function GetFirstOrderIIRLowPassFilterAlpha(sampleRate As Double, cutoff As Double) As Double
        'Dim dt As Double = 1.0R / samplerate
        'Dim rc As Double = 1.0R / (2.0R * Math.PI * cutoff)
        'Return dt / (rc + dt)

        ' Formula is ɑ = 2πfc / (fs+2πfc) or ɑ = tan(π(fc/fs)) / 1+tan(π(fc/fs)) 
        ' Cutoff must be below the Nyquist frequency (sampleRate / 2)
        If cutoff >= sampleRate / 2 Then Return 1
        Dim tanVal As Double =
            Math.Tan(Math.PI * cutoff / sampleRate)
        Return tanVal / (1 + tanVal)
    End Function

    Shared Sub ApplyInvertedFirstOrderIIRFilter(ByRef samples As Single(,), ByRef prevSample As Single(), alpha As Double)
        For smpIdx As Integer = 0 To samples.GetUpperBound(0)
            For spkIdx As Integer = 0 To samples.GetUpperBound(1)
                samples(smpIdx, spkIdx) = (alpha * prevSample(spkIdx)) * ((1 - alpha) * samples(smpIdx, spkIdx))
                prevSample(spkIdx) = samples(smpIdx, spkIdx)
            Next
        Next
    End Sub
    Shared Sub ApplyInvertedFirstOrderIIRFilter(ByRef samples As Single(,), ByRef prevSample As Single(), sampleRate As Double, cutoff As Double)
        Dim alpha As Double =
            GetInvertedFirstOrderIIRFilterAlpha(sampleRate, cutoff)
        ApplyInvertedFirstOrderIIRFilter(samples, prevSample, sampleRate, cutoff)
    End Sub

    Shared Function GetInvertedFirstOrderIIRFilterAlpha(sampleRate As Double, cutoff As Double) As Double
        ' Formula is:
        ' ɑ = 2 - cos(2π(fc/fs)) - √((2-cos(2π(fc/fs))²-1)
        Dim omega_c As Double =
            2 * Math.PI * (cutoff / sampleRate)
        Dim cos_omega As Double =
            Math.Cos(omega_c)
        Return 2 - cos_omega - Math.Sqrt(Math.Pow(2 - cos_omega, 2) - 1)
    End Function

    Shared Sub ApplyNearestNeighborResample(ByRef input As Single(,), ByRef output As Single(,))
        Dim idxRatio As Double =
            input.Length / output.Length

        For smpIdx As Integer = 0 To output.GetUpperBound(0)
            Dim fractInputIdx As Double =
                smpIdx * idxRatio
            Dim wholeInputIdx As Integer =
                Math.Floor(fractInputIdx)

            For spkIdx As Integer = 0 To output.GetUpperBound(1)
                output(smpIdx, spkIdx) =
                    input(wholeInputIdx, spkIdx)
            Next
        Next
    End Sub

    Shared Sub ApplyLinearResample(ByRef input As Single(,), ByRef output As Single(,))
        Dim idxRatio As Double =
            input.Length / output.Length

        For smpIdx As Integer = 0 To output.GetUpperBound(0)
            Dim fractInputIdx As Double =
                smpIdx * idxRatio
            Dim wholeInputIdx As Integer =
                Math.Floor(fractInputIdx)
            Dim r As Double =
                fractInputIdx - wholeInputIdx

            Dim lastInputIdx As Integer =
                Math.Max(0, wholeInputIdx - 1)

            For spkIdx As Integer = 0 To output.GetUpperBound(1)
                output(smpIdx, spkIdx) =
                    input(lastInputIdx, spkIdx) * r + input(wholeInputIdx, spkIdx) * (1 - r)
            Next
        Next
    End Sub

    Shared Sub ApplyCubicResample(ByRef input As Single(,), ByRef output As Single(,))
        Dim idxRatio As Double = input.Length / output.Length

        For smpIdx As Integer = 0 To output.GetUpperBound(0)
            Dim fractInputIdx As Double =
                smpIdx * idxRatio
            Dim wholeInputIdx As Integer =
                Math.Floor(fractInputIdx)
            Dim t As Integer =
                fractInputIdx - wholeInputIdx

            For spkIdx As Integer = 0 To output.GetUpperBound(1)
                Dim y0 As Double =
                    input(Math.Max(0, wholeInputIdx - 1), spkIdx)
                Dim y1 As Double =
                    input(wholeInputIdx, spkIdx)
                Dim y2 As Double =
                    input(Math.Min(input.GetUpperBound(0), wholeInputIdx + 1), spkIdx)
                Dim y3 As Double =
                    input(Math.Min(input.GetUpperBound(0), wholeInputIdx + 2), spkIdx)
                output(smpIdx, spkIdx) =
                    CubicResample(y0, y1, y2, y3, t)
            Next
        Next
    End Sub

    Shared Function CubicResample(y0 As Double, y1 As Double, y2 As Double, y3 As Double, t As Double) As Double
        Dim a As Double =
            -0.5 * y0 + 1.5 * y1 - 1.5 * y2 + 0.5 * y3
        Dim b As Double =
            y0 - 2.5 * y1 + 2.0 * y2 - 0.5 * y3
        Dim c As Double =
            -0.5 * y0 + 0.5 * y2
        Dim d As Double =
            y1
        Return (a * Math.Pow(t, 3)) + (b * Math.Pow(t, 2)) + (c * t) + d
    End Function

    'Shared Function CubicHermite6PoleResample(samples As Double(), n As Integer, x As Integer)

    'End Function

End Class