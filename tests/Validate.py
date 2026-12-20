"""检查发行视频的尺寸、时长、音轨与等待段。"""
from pathlib import Path
import subprocess as sp
import sys
import numpy as np

ff = sys.argv[1] if len(sys.argv)>1 else "ffmpeg"
movie = Path(sys.argv[2] if len(sys.argv)>2 else "SnowCrystalAGI/media/Starlight.mp4")
info = sp.run([ff, "-nostdin", "-hide_banner", "-i", str(movie),
               "-vf", "scale=256:144,format=gray", "-an", "-f", "rawvideo", "pipe:1"],
              capture_output=True, check=True)
details = info.stderr.decode(errors="replace")
assert all(x in details for x in ("1920x1080","60 fps","48000 Hz","stereo"))
frames = np.frombuffer(info.stdout,np.uint8).reshape(-1,144,256)
assert len(frames)==870
motion = np.abs(np.diff(frames.astype(np.int16),axis=0)).mean(axis=(1,2))
assert motion.min()>0
seam = np.abs(frames[630].astype(float)-frames[-1]).mean()
assert seam < 5
raw = sp.check_output([ff,"-v","error","-i",str(movie),"-map","0:a","-f","f32le","pipe:1"])
audio = np.frombuffer(raw,dtype=np.float32).reshape(-1,2)
assert len(audio)>=14.49*48000
assert np.max(abs(audio))<.97 and audio[4*48000:5*48000].std()>.05
assert audio[11*48000:].std()<.00001
print("OK", len(frames), "frames, loop delta",round(seam,3),"peak",round(float(abs(audio).max()),3))
