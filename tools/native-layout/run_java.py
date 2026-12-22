"""Compile and test the Java layout port. JAVA_HOME must name a JDK."""
from pathlib import Path
import os
import subprocess
import tempfile
from port import ROOT, JAVA

jdk=Path(os.environ['JAVA_HOME'])/'bin'
cache=Path.home()/'.gradle/caches/modules-2/files-2.1'
jars=[next((cache/p).rglob('*.jar')) for p in ['junit/junit/4.13.2','org.hamcrest/hamcrest-core/1.3','com.google.code.gson/gson/2.10.1']]
out=Path(tempfile.gettempdir())/'riseon-native-layout/jvm';out.mkdir(parents=True,exist_ok=True)
cp=';'.join(map(str,jars))
# The port alone at Java 8, the level the Android library compiles at, so a construct it cannot use fails here first.
subprocess.run([str(jdk/'javac.exe'),'--release','8','-d',str(out/'java8'),str(JAVA/'NativeLayout.java')],check=True)
subprocess.run([str(jdk/'javac.exe'),'-cp',cp,'-d',str(out),str(JAVA/'NativeLayout.java'),str(ROOT/'tools/native-layout/FixedNativeTextMeasure.java'),str(ROOT/'tools/native-layout/NativeLayoutGoldenTest.java')],check=True)
subprocess.run([str(jdk/'java.exe'),'-cp',str(out)+';'+cp,'org.junit.runner.JUnitCore','com.riseon.ads.admobnative.NativeLayoutGoldenTest'],cwd=ROOT,check=True)
