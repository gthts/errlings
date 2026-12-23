param([string]$Ziel)
Add-Type -AssemblyName System.Speech
$s = New-Object System.Speech.Synthesis.SpeechSynthesizer
$s.SelectVoice('Microsoft Hedda Desktop')
$fmt = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(44100, [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)
$laute = @{ oooo = 'Hooooooo.'; aaaa = 'Aaaaah!'; gaehnen = 'Huaaaaah.'; meckern = ('M' + [char]0xE4 + 'h, m' + [char]0xE4 + 'h, m' + [char]0xE4 + 'h!') }
foreach ($k in $laute.Keys) {
  $s.SetOutputToWaveFile("$Ziel\roh-$k.wav", $fmt)
  $s.Rate = -3
  if ($k -ne 'oooo' -and $k -ne 'gaehnen') { $s.Rate = -2; $s.Speak($laute[$k]); continue }
  $s.SpeakSsml("<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='de-DE'><prosody rate='x-slow'>" + $laute[$k] + "</prosody></speak>")
}
$s.SetOutputToNull()
