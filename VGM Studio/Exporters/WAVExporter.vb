Imports System.CodeDom
Imports VGM_Studio.VGM

Public Class WavExportOptions
    Inherits ExportOptions
    Public Property PSGEmu As WAVExporter.PSGEmu = WAVExporter.PSGEmu.NukedYMPSG
    Public Property OPNEmu As WAVExporter.OPNEmu = WAVExporter.OPNEmu.NukedOPN2
    Public Property OPMEmu As WAVExporter.OPMEmu = WAVExporter.OPMEmu.NukedOPM
End Class

Public Class WAVExporter
    Inherits Exporter

    Public Overloads Property Options As WavExportOptions

    Private ReadOnly sampleData As List(Of Single)

    Public Enum PSGEmu As Integer
        Internal = 0
        NukedYMPSG = 1
    End Enum

    Public Enum OPNEmu As Integer
        Internal = 0
        NukedOPN2 = 1
    End Enum

    Public Enum OPMEmu As Integer
        Internal = 0
        NukedOPM = 1
    End Enum

    Protected NukedYMPSGChipState As Nuked.YMPSG.ChipState
    Protected NukedYMPSGChipState2 As Nuked.YMPSG.ChipState

    Protected NukedOPN2ChipState As Nuked.OPN2.ChipState
    Protected NukedOPN2ChipState2 As Nuked.OPN2.ChipState

    Protected NukedOPMChipState2 As Nuked.OPM.ChipState
    Protected NukedOPMChipState As Nuked.OPM.ChipState

    Sub New(ByRef vgmfile As VGMFile, options As WavExportOptions)
        MyBase.New(vgmfile, options)

        Dim extSampleClockFreq As Integer = VGM_Sample_Rate * SampleRateScale

        _Options = options
        sampleData = New List(Of Single)

        For Each chipInfo As ChipInfo In vgmfile.Chips.Values

            Select Case chipInfo.Type
                Case ChipType.SN76489
                    Select Case options.PSGEmu
                        Case PSGEmu.NukedYMPSG
                            Dim info As SN76489Info = chipInfo
                            NukedYMPSGChipState = New Nuked.YMPSG.ChipState
                            Nuked.YMPSG.Init(NukedYMPSGChipState, extSampleClockFreq, info.Clock)
                            Nuked.YMPSG.SetFilter(NukedYMPSGChipState, 3390)
                    End Select

                Case ChipType.YM2203, ChipType.YM2612, ChipType.YM2608, ChipType.YM2610
                    Select Case options.OPNEmu
                        Case OPNEmu.NukedOPN2
                            NukedOPN2ChipState = New Nuked.OPN2.ChipState
                            If chipInfo.Type = ChipType.YM2612 Then
                                Nuked.OPN2.SetChipType(Nuked.OPN2.ChipMode.ym2612)
                            Else
                                Nuked.OPN2.SetChipType(Nuked.OPN2.ChipMode.ym3438)
                            End If
                            If chipInfo.Type = ChipType.YM2203 Then
                                Nuked.OPN2.Reset(NukedOPN2ChipState, extSampleClockFreq, chipInfo.Clock * 2)
                            Else
                                Nuked.OPN2.Reset(NukedOPN2ChipState, extSampleClockFreq, chipInfo.Clock)
                            End If
                            Nuked.OPN2.SetFilter(NukedOPN2ChipState, 5894.6)
                            If chipInfo.IsDual Then
                                NukedOPN2ChipState2 = New Nuked.OPN2.ChipState
                                If chipInfo.Type = ChipType.YM2203 Then
                                    Nuked.OPN2.Reset(NukedOPN2ChipState2, extSampleClockFreq, chipInfo.Clock * 2)
                                Else
                                    Nuked.OPN2.Reset(NukedOPN2ChipState2, extSampleClockFreq, chipInfo.Clock)
                                End If
                            End If
                    End Select

                Case ChipType.YM2151
                    NukedOPMChipState = New Nuked.OPM.ChipState
                    Nuked.OPM.Reset(NukedOPMChipState, 0, extSampleClockFreq, chipInfo.Clock)
                    Nuked.OPM.SetFilter(NukedOPMChipState, 5894.6)

                Case ChipType.RF5C68_8bit, ChipType.RF5C68_16bit
                    RF5C68Chip?.Reset()

                Case ChipType.RF5C164_8bit, ChipType.RF5C164_16bit
                    RF5C164Chip?.Reset()

                Case ChipType.SegaPCM
                    SegaPCMChip?.Reset()

            End Select

        Next

    End Sub

    Public Overrides Sub Save(fileName As String)
        Dim wf As New WAV.WAVFile(VGM_Sample_Rate * SampleRateScale, sampleData.ToArray, 2)
        wf.Save(fileName)
    End Sub


    ' ********************************
    ' *** VGM command processors
    Protected Overrides Sub ProcessPSG(cmd As ChipCommand)
        Dim value As Byte = cmd.Value(0)

        If Options.PSGEmu = PSGEmu.NukedYMPSG Then
            Nuked.YMPSG.WriteBuffered(NukedYMPSGChipState, value)
        Else
            SN76489Chip?.Write(value)
        End If
    End Sub

    Protected Overrides Sub ProcessYM2612(port As OPN.PortIndex, cmd As ChipCommand)
        Dim addr As OPN.RegAddr = cmd.Value(0)
        Dim value As Byte = cmd.Value(1)

        If Options.OPNEmu = OPNEmu.NukedOPN2 Then
            Dim chip As Nuked.OPN2.ChipState =
                If(cmd.ChipIndex = 0, NukedOPN2ChipState, NukedOPN2ChipState2)
            Nuked.OPN2.WriteBuffered(chip, port * 2, cmd.Value(0))
            Nuked.OPN2.WriteBuffered(chip, (port * 2) + 1, cmd.Value(1))
        Else
            YM2612Chip?.Write(port, addr, value)
        End If
    End Sub

    Protected Overrides Sub ProcessYM2151(cmd As ChipCommand)
        Dim addr As Byte = cmd.Value(0)
        Dim value As Byte = cmd.Value(1)

        Select Case Options.OPMEmu
            Case OPMEmu.NukedOPM
                Nuked.OPM.WriteBuffered(NukedOPMChipState, 0, addr)
                Nuked.OPM.WriteBuffered(NukedOPMChipState, 1, value)
            Case OPMEmu.Internal
                'YM2151Chip?.Write(port, addr, value)
        End Select
    End Sub

    Protected Overrides Sub ProcessYM2203(cmd As ChipCommand)
        Dim addr As OPN.RegAddr = cmd.Value(0)
        Dim value As Byte = cmd.Value(1)

        'Reroute YM2203 commands to the YM2149 chip
        If addr < &H20 Then
            YM2149Chip?.Write(addr, value)
        End If

        Select Case Options.OPNEmu
            Case OPNEmu.NukedOPN2
                Dim chip As Nuked.OPN2.ChipState =
                    If(cmd.ChipIndex = 0, NukedOPN2ChipState, NukedOPN2ChipState2)
                Nuked.OPN2.WriteBuffered(chip, 0, cmd.Value(0))
                Nuked.OPN2.WriteBuffered(chip, 1, cmd.Value(1))

            Case OPNEmu.Internal

        End Select

    End Sub

    Protected Overrides Sub ProcessWriteFromDataBank()
        Dim data As Byte =
            DataBank(DataBankOffset)

        Select Case Options.OPNEmu
            Case OPNEmu.NukedOPN2
                Nuked.OPN2.WriteBuffered(NukedOPN2ChipState, 0, OPN.RegAddr.PCMDataHi)
                Nuked.OPN2.WriteBuffered(NukedOPN2ChipState, 1, data)
            Case OPNEmu.Internal
                'TODO: Fix this so it works with other types of data
                YM2612Chip?.Write(0, OPN.RegAddr.PCMDataHi, data)
        End Select

        DataBankOffset += 1
    End Sub


    Protected Overrides Sub ProcessWait(sampleCount As Integer)
        MyBase.ProcessWait(sampleCount)

        sampleCount *= SampleRateScale
        If sampleCount <= 0 Then
            Exit Sub
        End If

        Dim samples(sampleCount - 1, 1) As Single
        Dim mixedSamples(sampleCount - 1, 1) As Single

        'TODO: Change this so that is loops through active sound chips instead
        For Each chipInfo As ChipInfo In VGMFile.Chips.Values

            Select Case chipInfo.Type

                Case ChipType.SN76489
                    Select Case Options.PSGEmu
                        Case PSGEmu.NukedYMPSG
                            Dim ym7101samples(sampleCount - 1) As Integer
                            Nuked.YMPSG.GenerateStream(NukedYMPSGChipState, ym7101samples, sampleCount)
                            For smpIdx As Integer = 0 To ym7101samples.GetUpperBound(0)
                                For spkIdx As Integer = 0 To 1
                                    mixedSamples(smpIdx, spkIdx) += ym7101samples(smpIdx) / 16384
                                Next
                            Next
                        Case PSGEmu.Internal
                            SN76489Chip?.GenerateSamples(samples)
                            For smpIdx As Integer = 0 To samples.GetUpperBound(0)
                                For spkIdx As Integer = 0 To 1
                                    mixedSamples(smpIdx, spkIdx) += samples(smpIdx, spkIdx) * 0.75
                                Next
                            Next
                    End Select

                Case ChipType.YM2203, ChipType.YM2612, ChipType.YM2608, ChipType.YM2610
                    Select Case Options.OPNEmu
                        Case OPNEmu.NukedOPN2
                            Dim dual As Boolean =
                                chipInfo.IsDual
                            Dim idx As Integer = 0
                            Dim chip As Nuked.OPN2.ChipState
                            Do
                                Dim ym3438samples(sampleCount - 1, 1) As Integer
                                chip = If(idx = 0, NukedOPN2ChipState, NukedOPN2ChipState2)
                                Nuked.OPN2.GenerateStream(chip, ym3438samples, sampleCount)
                                For smpIdx As Integer = 0 To ym3438samples.GetUpperBound(0)
                                    For spkIdx As Integer = 0 To 1
                                        mixedSamples(smpIdx, spkIdx) += ym3438samples(smpIdx, spkIdx) / If(YM2203Chip IsNot Nothing, 32767, 16383)
                                    Next
                                Next
                                If dual Then
                                    idx += 1
                                    dual = False
                                Else
                                    Exit Do
                                End If
                            Loop

                        Case OPNEmu.Internal
                            'YM2612Chip?.GenerateSamples(samples)
                            'For smpIdx As Integer = 0 To samples.GetUpperBound(0)
                            '    For spkIdx As Integer = 0 To 1
                            '        mixedSamples(smpIdx, spkIdx) += samples(smpIdx, i) * 0.5
                            '    Next
                            'Next

                    End Select

                    If chipInfo.Type = ChipType.YM2203 Then
                        YM2149Chip?.GenerateSamples(samples)
                        For smpIdx As Integer = 0 To samples.GetUpperBound(0)
                            For spkIdx As Integer = 0 To 1
                                mixedSamples(smpIdx, spkIdx) += samples(smpIdx, spkIdx) * 0.75
                            Next
                        Next
                    End If

                Case ChipType.YM2151
                    Select Case Options.OPMEmu
                        Case OPMEmu.NukedOPM
                            Dim dual As Boolean =
                                chipInfo.IsDual
                            Dim idx As Integer = 0
                            Dim chip As Nuked.OPM.ChipState
                            Do
                                Dim ym2151samples(sampleCount - 1, 1) As Integer
                                chip = If(idx = 0, NukedOPMChipState, NukedOPMChipState2)
                                Nuked.OPM.GenerateStream(chip, ym2151samples, sampleCount)
                                For smpIdx As Integer = 0 To ym2151samples.GetUpperBound(0)
                                    For spkIdx As Integer = 0 To 1
                                        mixedSamples(smpIdx, spkIdx) += ym2151samples(smpIdx, spkIdx) / 16383
                                    Next
                                Next
                                If dual Then
                                    idx += 1
                                    dual = False
                                Else
                                    Exit Do
                                End If
                            Loop

                        Case OPMEmu.Internal

                    End Select

                Case ChipType.AY8910
                    Dim ayInfo As AY8910Info = chipInfo
                    Select Case ayInfo.AYType
                        Case AYTypeValue.AY8910, AYTypeValue.YM2149
                            YM2149Chip?.GenerateSamples(samples)
                            For smpIdx As Integer = 0 To samples.GetUpperBound(0)
                                For spkIdx As Integer = 0 To 1
                                    mixedSamples(smpIdx, spkIdx) += samples(smpIdx, spkIdx) * 0.5
                                Next
                            Next
                    End Select

                Case ChipType.RF5C68_8bit, ChipType.RF5C68_16bit
                    RF5C68Chip?.GenerateSamples(samples)
                    For smpIdx As Integer = 0 To samples.GetUpperBound(0)
                        For spkIdx As Integer = 0 To 1
                            mixedSamples(smpIdx, spkIdx) += samples(smpIdx, spkIdx)
                        Next
                    Next

                Case ChipType.RF5C164_8bit, ChipType.RF5C164_16bit
                    RF5C164Chip?.GenerateSamples(samples)
                    For smpIdx As Integer = 0 To samples.GetUpperBound(0)
                        For spkIdx As Integer = 0 To 1
                            mixedSamples(smpIdx, spkIdx) += samples(smpIdx, spkIdx)
                        Next
                    Next

                Case ChipType.SegaPCM
                    SegaPCMChip?.GenerateSamples(samples)
                    For smpIdx As Integer = 0 To samples.GetUpperBound(0)
                        For spkIdx As Integer = 0 To 1
                            mixedSamples(smpIdx, spkIdx) += samples(smpIdx, spkIdx)
                        Next
                    Next

            End Select

        Next

        'Interleave samples
        With sampleData
            For smpIdx As Integer = 0 To sampleCount - 1
                For spkIdx As Integer = 0 To 1
                    .Add(mixedSamples(smpIdx, spkIdx))
                Next
            Next
        End With

    End Sub

End Class