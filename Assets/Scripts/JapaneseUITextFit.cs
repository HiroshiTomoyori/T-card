using UnityEngine;
using UnityEngine.UI;

// Size text within its existing layout; never hide overflow or change card/image geometry.
[DefaultExecutionOrder(11000),DisallowMultipleComponent]
public sealed class JapaneseUITextFit:MonoBehaviour
{
 Text label;int originalSize,originalMax,originalMin,lastSize,lastMax;bool originalBest,adjusted;
 string lastText;Vector2 lastRect;Font lastFont;
 readonly TextGenerator generator=new TextGenerator();
 void LateUpdate(){if(label==null)label=GetComponent<Text>();if(label==null)return;
  if(!UILocalization.Japanese&&!UILocalization.HasJapanese(label.text)){if(adjusted){label.fontSize=originalSize;label.resizeTextForBestFit=originalBest;label.resizeTextMaxSize=originalMax;label.resizeTextMinSize=originalMin;adjusted=false;}return;}
  if(!adjusted){originalSize=label.fontSize;originalBest=label.resizeTextForBestFit;originalMax=label.resizeTextMaxSize;originalMin=label.resizeTextMinSize;adjusted=true;}
  var rect=label.rectTransform.rect.size;if(rect.x<1||rect.y<1)return;
  if(lastText==label.text&&lastRect==rect&&lastFont==label.font&&label.fontSize==lastSize&&label.resizeTextMaxSize==lastMax)return;
  int maximum=originalBest?Mathf.Max(originalSize,originalMax):originalSize;
  var settings=label.GetGenerationSettings(rect);settings.resizeTextForBestFit=false;settings.verticalOverflow=VerticalWrapMode.Overflow;
  int size=maximum,minimum=Mathf.Max(8,Mathf.RoundToInt(maximum*.42f));
  for(;size>minimum;size--){settings.fontSize=size;generator.Populate(label.text,settings);float height=generator.GetPreferredHeight(label.text,settings)/label.pixelsPerUnit;
   bool orphan=false;var lines=generator.lines;for(int n=1;n<lines.Count;n++){int start=lines[n].startCharIdx,end=n+1<lines.Count?lines[n+1].startCharIdx:label.text.Length;if(start>0&&start<label.text.Length&&label.text[start-1]!='\n'&&end>start){string tail=System.Text.RegularExpressions.Regex.Replace(label.text.Substring(start,Mathf.Min(end,label.text.Length)-start),"<[^>]+>","").Trim();if(tail.Length==1){orphan=true;break;}}}
   if(height<=rect.y+.1f&&!orphan)break;
  }
  label.fontSize=size;label.resizeTextForBestFit=false;lastSize=size;lastMax=label.resizeTextMaxSize;lastText=label.text;lastRect=rect;lastFont=label.font;
 }
}
