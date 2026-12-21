using System;
using BeastsAndBanners.Core;
namespace BeastsAndBanners.Combat
{
    /// <summary>Original simultaneous, deterministic four-class battle model. Units are conserved across rounds.</summary>
    public static class BattleResolver
    {
        static readonly double[] Attack={1.0,1.20,1.10,1.38}, Defense={1.20,.95,.88,.74};
        // Rows: attacking classes (I,C,A,S). Columns: defending classes.
        static readonly double[,] Counter={
            {1,1.27,.82,1.12},
            {.82,1,1.27,1.14},
            {1.27,.82,1,.91},
            {1.09,.83,1.11,1}
        };
        public static int Sum(int[] a)=>a[0]+a[1]+a[2]+a[3];
        static int[] Damage(int[] attacker,int[] defender,double modifier)
        {
            var loss=new int[4];int total=Sum(defender);if(total==0||Sum(attacker)==0)return loss;
            for(int d=0;d<4;d++){
                if(defender[d]==0)continue;double raw=0;
                for(int a=0;a<4;a++)raw+=attacker[a]*Attack[a]*Counter[a,d];
                raw*=modifier*.074*(defender[d]/(double)total)/Defense[d];
                loss[d]=Math.Min(defender[d],Math.Max(0,(int)Math.Min(int.MaxValue,Math.Round(raw,MidpointRounding.AwayFromZero))));
            }
            if(Sum(loss)==0){int best=0;for(int i=1;i<4;i++)if(defender[i]>defender[best])best=i;loss[best]=1;}
            return loss;
        }
        public static BattleResultData Resolve(GameState s,int stage)
        {
            stage=Math.Max(1,Math.Min(10000,stage));
            return Resolve(s,stage,14+stage*5,false,"Campaign encounter");
        }
        public static BattleResultData Resolve(GameState s,int stage,int enemySize,bool wild,string siteName)
        {
            stage=Math.Max(1,Math.Min(10000,stage));enemySize=Math.Max(1,Math.Min(200000,enemySize));
            int[] p={Math.Max(0,s.infantry),Math.Max(0,s.cavalry),Math.Max(0,s.archers),Math.Max(0,s.siege)},initial=(int[])p.Clone();
            int[] e;
            if(wild){int c=enemySize/3;e=new[]{enemySize-c,c,0,0};}
            else{int i=enemySize/2,c=enemySize/5,siege=stage>=3?enemySize/10:0;e=new[]{i,c,enemySize-i-c-siege,siege};}
            int initialEnemy=Sum(e);
            double hero=1+s.wolfStars*.12+s.wolfLevel*.025+s.tactics*.055;
            if(s.wolfElement==1)hero+=.08;if(s.wolfElement==3)hero+=.05;
            double defense=1+s.wolfStars*.035+s.tactics*.035+(s.wolfElement==2?.08:0)+(s.wolfElement==0?.045:0);
            var result=new BattleResultData{stage=stage,siteName=siteName,playerStart=Sum(p),enemyStart=initialEnemy,playerComposition=(int[])p.Clone(),enemyComposition=(int[])e.Clone()};
            for(int round=1;round<=10&&Sum(p)>0&&Sum(e)>0;round++){
                int[] pl=Damage(e,p,(1+stage*.012)/defense),el=Damage(p,e,hero);
                for(int i=0;i<4;i++){p[i]-=pl[i];e[i]-=el[i];}
                result.rounds.Add(new BattleRoundData{round=round,playerLosses=Sum(pl),enemyLosses=Sum(el),playerRemaining=Sum(p),enemyRemaining=Sum(e),playerComposition=(int[])p.Clone(),enemyComposition=(int[])e.Clone()});
            }
            result.infantryLost=initial[0]-p[0];result.cavalryLost=initial[1]-p[1];result.archersLost=initial[2]-p[2];result.siegeLost=initial[3]-p[3];result.enemyLost=initialEnemy-Sum(e);
            result.victory=Sum(p)>0&&(Sum(e)==0||(double)Sum(p)/Math.Max(1,Sum(initial))>(double)Sum(e)/initialEnemy);
            return result;
        }
    }
}
