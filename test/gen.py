import subprocess,os,json
bg="background:radial-gradient(circle at 20% 30%,#f9c,transparent 30%),radial-gradient(circle at 70% 60%,#8cf,transparent 35%),repeating-linear-gradient(35deg,#567 0 14px,#a86 14px 22px,#dca 22px 40px)"
base="margin:0;box-sizing:border-box;font-family:'Noto Sans CJK JP';width:100vw;height:100vh;overflow:hidden;"
box="background:rgba(15,20,50,.78);color:#fff;"
T={
"1-plain":(1000,200,box+"padding:22px 40px;font-size:30px;line-height:1.6","<div style='color:#fd8;font-size:26px'>【美咲】</div>「もう、遅いよ！ 三十分も待ったんだからね。<br>　……でも、来てくれて嬉しい」"),
"2-ruby":(1000,220,box+"padding:26px 40px;font-size:30px;line-height:2.1","<ruby>黄昏<rt>たそがれ</rt></ruby>の<ruby>校舎<rt>こうしゃ</rt></ruby>に、<ruby>鐘<rt>かね</rt></ruby>の音が響いていた。<br>彼女は<ruby>踵<rt>きびす</rt></ruby>を返し、何も言わずに去っていった。"),
"3-vertical":(420,620,box+"padding:30px;font-size:30px;line-height:2;writing-mode:vertical-rl","その夜、私は<ruby>古<rt>ふる</rt></ruby>い日記を見つけた。<br>最後のページには、ただ一言、<br>「ごめんなさい」と書かれていた。"),
"4-outline":(1000,180,bg+";padding:30px 40px;font-size:32px;line-height:1.7;color:#fff;font-weight:700;-webkit-text-stroke:5px #223;paint-order:stroke fill","俺は別に、あいつのことなんか気にしてない。<br>そう自分に言い聞かせながら、足は駅へ向かっていた。"),
"5-choice":(700,300,bg+";padding:30px;font-size:26px;text-align:center","".join(f"<div style='background:rgba(0,0,60,.75);color:#fff;margin:0 0 16px;padding:14px'>{s}</div>" for s in["追いかけて謝る","このまま家に帰る","先輩に電話して相談する"])),
"7-serif":(1000,190,box+"padding:24px 40px;font-size:30px;line-height:1.7;font-family:'Noto Serif CJK JP'","　「……ねえ、覚えてる？　あの日の約束」<br>　風が吹いて、彼女の長い髪がふわりと揺れた。"),
"8-notext":(1000,180,bg,""),
"6-small":(760,120,box+"padding:18px 24px;font-size:17px;line-height:1.7","　先生の話によると、この島には昔から妙な言い伝えがあるらしい。満月の晩に海へ出た者は、<br>二度と戻ってこないのだという。もちろん、俺はそんな迷信を信じちゃいなかった。"),
}
for n,(w,h,css,html) in T.items():
    open("t.html","w").write(f"<meta charset=utf-8><style>rt{{font-size:.45em}}</style><body lang=ja style=\"{base}{css}\">{html}")
    subprocess.run(["google-chrome","--headless","--no-sandbox","--hide-scrollbars",f"--window-size={w},{h}",f"--screenshot={n}.png","t.html"],stderr=subprocess.DEVNULL)
os.remove("t.html")
