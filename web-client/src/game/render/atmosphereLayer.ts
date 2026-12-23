import type { MapTerrainSnapshot } from "../../api/types";
import type { GameSettings } from "../gameSettings";
import { getCanvasTheme } from "./themeTokens";
export function renderAtmosphereLayer(ctx: CanvasRenderingContext2D, width: number, height: number, elapsed: number, terrain: MapTerrainSnapshot, settings: GameSettings): void {
  const theme=getCanvasTheme(), area=terrain.areaId, level=settings.vfxLevel, count=level==="low"?12:level==="medium"?28:46;
  const ash=/AR01|AR05|AR06|AR09|AR14/.test(area), fog=/AR02|AR07|AR12|AR13/.test(area), frost=area==="AR10", storm=/AR11|AR03|AR08/.test(area), hub=Boolean(terrain.isTown || /AR04|AR15|AR16/.test(area));
  if(ash||fog||frost||storm||hub){ctx.save(); for(let i=0;i<count;i++){const phase=(elapsed*(fog?.018:frost?.11:.045)+i*.618)%1, x=(i*97.31+phase*width*1.2)%width, y=(i*53.77+(frost?phase*height:Math.sin(elapsed*.3+i)*28))%height; ctx.globalAlpha=(level==="low"?.12:.2)*(0.5+Math.sin(elapsed+i)*.25);ctx.fillStyle=frost?theme.frostGlow:hub?theme.interactableGold:ash?theme.textMuted:storm?theme.textHighlight:theme.resEs; if(fog){ctx.beginPath();ctx.ellipse(x,y,25,5,0,0,Math.PI*2);ctx.fill();}else{ctx.beginPath();ctx.arc(x,y,frost?1.5:1,0,Math.PI*2);ctx.fill();}} ctx.restore(); }
  if(storm){ctx.save();ctx.globalAlpha=(.025+Math.max(0,Math.sin(elapsed*1.7))*.035)*(level==="high"?1:.5);ctx.fillStyle=theme.textHighlight;ctx.fillRect(0,0,width,height);ctx.restore();}
  const g=ctx.createRadialGradient(width/2,height/2,Math.min(width,height)*.28,width/2,height/2,Math.max(width,height)*.75);g.addColorStop(0,"rgba(0,0,0,0)");g.addColorStop(1,"rgba(0,0,0,0.28)");ctx.fillStyle=g;ctx.fillRect(0,0,width,height);
}
