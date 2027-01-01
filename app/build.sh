# 쓰는 법: bash app/build.sh [probe|change|media]   Visual Studio 2022 의 C# 컴파일러가 필요하다
cd "$(dirname "$0")"; export MSYS2_ARG_CONV_EXCL='*'
CSC="/c/Program Files/Microsoft Visual Studio/2022/Community/MSBuild/Current/Bin/Roslyn/csc.exe"; F='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'; K='C:\Program Files (x86)\Windows Kits\10\UnionMetadata\10.0.22621.0\Windows.winmd'; R='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.7.2'
REF=(-nologo -utf8output -codepage:65001 -optimize -platform:x64 -langversion:7.3 -nowarn:0649,0169,1998,4014 "-lib:$F,$F\\WPF" -r:WindowsBase.dll -r:PresentationCore.dll -r:PresentationFramework.dll -r:System.Xaml.dll -r:UIAutomationTypes.dll -r:UIAutomationClient.dll -r:System.Management.dll -r:System.Numerics.dll -r:System.Numerics.Vectors.dll -r:Microsoft.CSharp.dll "-r:$K" -r:System.Runtime.WindowsRuntime.dll -r:System.Runtime.InteropServices.WindowsRuntime.dll "-r:$R\\Facades\\System.Runtime.dll")
if [ "$1" = media ]; then "$CSC" "${REF[@]}" -target:exe "-out:..\\test\\Media.exe" "..\\test\\Media.cs"
elif [ "$1" = change ]; then "$CSC" "${REF[@]}" -target:exe "-out:..\\test\\Change.exe" "..\\test\\Change.cs" Native.cs Sound.cs Gear.cs
elif [ "$1" = probe ]; then "$CSC" "${REF[@]}" -target:exe '-out:..\test\Probe.exe' '..\test\Probe.cs' Native.cs Sound.cs Gear.cs
else "/c/Program Files (x86)/Windows Kits/10/bin/10.0.22621.0/x64/fxc.exe" /nologo /T ps_3_0 /E main /Fo warp.ps warp.hlsl | grep -v "compilation object save succeeded"
"$CSC" "${REF[@]}" -resource:warp.ps,warp.ps -target:winexe -win32manifest:app.manifest -win32icon:icon.ico "-out:${OUT:-..\\Layer.exe}" '*.cs'; fi
