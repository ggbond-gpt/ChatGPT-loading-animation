import subprocess as sp
from pathlib import Path
import sys
ff=sys.argv[1] if len(sys.argv)>1 else 'ffmpeg'
def encode():
 with sp.Popen(['build/Render.exe'],stdout=sp.PIPE) as cine:
  sp.run([ff,'-n','-v','error','-f','rawvideo','-s','1920x1080','-pix_fmt','bgra','-r','60','-i','pipe:0','-i','build/score.wav','-af','apad=whole_dur=14.5','-vf','scale=out_color_matrix=bt709,format=yuv420p','-colorspace','bt709','-color_trc','bt709','-color_primaries','bt709','-c:v','libx264','-crf','14','-preset','veryfast','-threads','5','-g','117','-force_key_frames','10.5','-c:a','aac','-b:a','224k','-movflags','+faststart','build/base.mp4'],stdin=cine.stdout,check=True)
 assert cine.returncode==0
def preview():
 sp.run([ff,'-n','-v','error','-i','build/base.mp4','-t','10.500','-vf','fade=t=out:st=10.22:d=0.28','-c:v','libx264','-threads','7','-crf','14','-preset','veryfast','-c:a','aac','-b:a','224k','-movflags','+faststart','build/base-preview.mp4'],check=True)

if __name__!='__main__': raise SystemExit('请直接运行本脚本')
encode()
preview()
original = 'build/base.mp4'
preview = 'build/base-preview.mp4'
movie = 'build/SnowCrystalAGI/media/Starlight.mp4'
sample = 'build/Preview.mp4'
# 从第 501 帧开始叠字，静音等待段保持最后的标题，避免反复播放入场动画。
compose = ('[1:v]setpts=PTS+501[caption];'
           '[0:v][caption]overlay=x=0:y=764:eof_action=repeat:repeatlast=1:format=yuv420,split=2[master][copy];'
           '[copy]trim=end_frame=630,fade=t=out:st=10.22:d=0.28[demo]')
encoding = ['-c:v','libx264','-crf','13','-preset','veryfast','-threads','5',
            '-g','117','-colorspace','bt709','-color_trc','bt709','-color_primaries','bt709',
            '-c:a','copy','-movflags','+faststart']
with sp.Popen(['build/Title.exe'],stdout=sp.PIPE) as captions:
    sp.run([ff,'-nostdin','-n','-v','error','-i',original,
            '-f','rawvideo','-s','1120x316','-pix_fmt','bgra','-framerate','60','-i','pipe:0',
            '-i',preview,'-filter_complex',compose,
            '-map','[master]','-map','0:a',*encoding,'-force_key_frames','10.5',movie,
            '-map','[demo]','-map','2:a',*encoding,sample],stdin=captions.stdout,check=True)
assert captions.returncode == 0
