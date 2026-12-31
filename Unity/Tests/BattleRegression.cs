using System;
using System.Collections.Generic;
using Hanser.Battle;

namespace Hanser.Tests
{
    // 只验证规则层。美术加载、鼠标拖放、投影和实际画面仍须在 Unity Play 中检查。
    public static class BattleRegression
    {
        static void Expect(bool ok,string what)
        {
            if(!ok) throw new InvalidOperationException(what);
        }
        static SkillPlan Cast(BattleModel b,int skill,int target=3)
        {
            int slot=b.hand.IndexOf(skill);
            var p=b.Plan(slot,b.cards[skill].target==0?-1:target);
            Expect(p!=null && p.useful,"Expected skill "+skill);
            b.Play(p);
            return p;
        }
        static int Flag(Charm c) => 1<<(int)c;
        static void Deck(BattleModel b)
        {
            for(int i=0;i<9;i++)
            {
                int copies=b.Copies(i,0)+b.Copies(i,1)+b.Copies(i,2);
                Expect(copies==(b.units[i/3].Alive?2:0),"Deck conservation "+i);
            }
        }
        static SkillPlan Vary(BattleModel b,int id,int target=3,bool free=false,float x=0,float z=0)
        {
            int slot=b.hand.IndexOf(id);
            Card card=b.InSlot(slot,true);
            Expect(card!=null && b.VariationLock(slot)==null,"Variation unavailable "+id);
            int before=b.energy, revision=b.Revision;
            SkillPlan p=b.Plan(slot,card.target==0?-1:target,free,x,z,true);
            Expect(p!=null && p.useful && !b.varied && b.energy==before && b.Revision==revision,
                   "Preview mutates resources "+id);
            b.Play(p);
            Expect(b.varied && b.Revision==revision+1 && b.energy==before-card.cost+(p.relay?1:0),"Variation cost");
            b.Play(p);
            Expect(b.Revision==revision+1,"Replayed variation");
            return p;
        }
        static BattleModel WithCard(int id,int[] team=null)
        {
            for(int seed=1;seed<200;seed++)
            {
                var b=new BattleModel(seed,team,encounter:1);
                b.EndTurn();
                if(b.hand.Contains(id)) return b;
            }
            throw new InvalidOperationException("No deal");
        }
        static void Variations()
        {
            for(int hero=0;hero<Roster.Heroes.Length;hero++) for(int n=0;n<3;n++)
            {
                var v=Roster.Alternate(hero,3+n);
                Expect(v.id==3+n && v.owner==1 && v.cost==Roster.Heroes[hero].deck[n].cost &&
                    v.variation!=Cadenza.None,"Stable owner and cost "+hero);
            }
            var b=new BattleModel(encounter:1);
            float x=b.units[0].x,z=b.units[0].z;
            var ret=Vary(b,0);
            Expect(!ret.surf && ret.value[3]==31 && b.units[0].x==x && b.units[0].z==z &&
                b.Threatened(0) && b.Plan(b.hand.IndexOf(3),3,vary:true)==null,"Return and once per turn");
            b.EndTurn();
            Expect(!b.varied && b.units[0].hp<103,"Reset variation");
            b=new BattleModel(encounter:1);
            var gather=Vary(b,1);
            Expect(gather.count==3 && b.units[4].x==gather.wedgeX[0] && b.units[0].shield==0,"Vortex");
            b=WithCard(2);
            int hp=b.units[0].hp;
            Vary(b,2,0);
            Expect(b.units[0].hp==Math.Min(103,hp+24) && b.units[0].shield==18 && b.units[1].shield==0,"Rescue");
            b=new BattleModel(encounter:1);
            Vary(b,3,3,true,1,1.5f);
            Expect(b.units[3].mark==1 && b.units[4].mark==1,"Spread");
            b=new BattleModel(encounter:1,expert:true);
            Expect(b.Plan(b.hand.IndexOf(4),3,vary:true)==null,"Freeze needs mark");
            Cast(b,3);
            int poise=b.poise;
            Vary(b,4);
            Expect(b.intent.sealedMove && b.EncoreDamage==0 && b.units[3].mark==0 && b.poise==poise,"Seal");
            b.EndTurn();
            Expect(b.units[0].hp==103 && b.poise==poise && b.intent.Attacks,"Freeze lasts once");
            b=WithCard(5);
            Expect(b.VariationLock(b.hand.IndexOf(5))!=null,"No previous card");
            int other=b.hand.Find(id=>id!=5 && b.cards[id].target==1);
            Cast(b,other);
            Expect(Vary(b,5).recover==other && b.hand.Contains(other) && b.hand.Count==4,"Recall previous card");
            Deck(b);
            b=WithCard(6);
            z=b.units[2].z;
            Expect(Vary(b,6).value[3]==21 && b.units[2].z==z,"Pierce");
            b=WithCard(7);
            Expect(b.VariationLock(b.hand.IndexOf(7))!=null,"No cannon");
            b.charge=100;
            b.Ultimate(2);
            var p=Vary(b,7);
            Expect(p.salvo==2 && p.value[3]==53+18 && p.pearlHit==18 && b.turretCharges==0 && !p.follow,"Double fire");
            b=new BattleModel(encounter:1);
            p=Vary(b,8,3,true,5.7f,2.8f);
            Expect(p.count==0 && b.intent.decoy && !b.Threatened(0) && b.turretCharges==0 &&
                b.intent.dirX>0 && !b.rodeWave,"Decoy on empty ground");
            b=new BattleModel(encounter:1);
            b.units[4].hp=1;
            Cast(b,3,4);
            Expect(b.pearls==1,"Pearl earned");
            p=Cast(b,0);
            Expect(p.value[3]==37 && p.stagger==31 && b.pearls==0,"Pearl offense");
            b=WithCard(2);
            b.charge=100;
            b.Ultimate(0);
            Expect(b.pearls==2,"Pearls from ultimate");
            p=Cast(b,2);
            Expect(p.pearlGuard==16 && b.units[0].shield==42 && b.pearls==1,"Pearl defense");
            b=new BattleModel(encounter:1);
            b.units[3].hp=240;
            Cast(b,3);
            Expect(b.interlude && b.intent.ripples==0,"No mid-round hazard");
            b.ResolveInterlude(2);
            b.EndTurn();
            Expect(b.intent.ripples==3 && b.ThreatAt(0,b.units[5].x,b.units[5].z),"Two echo zones");
            b.charge=100;
            b.Ultimate(0);
            Expect(b.intent.ripples==0 && b.pearls==2,"Bells cancel zones");
            b=new BattleModel(encounter:1);
            b.units[3].hp=240; b.charge=100; b.Ultimate(0);
            b.ResolveInterlude(0);b.EndTurn();
            Expect(b.Wedges==1 && b.intent.ripples==1,"Phase two returns one missing bell");
        }
        static void SpecialCases()
        {
            var b=new BattleModel(team:new[]{4,8,5});
            Vary(b,0);
            Expect(b.switches==2 && b.units[3].mark==1 && b.Exchange(0) && b.Exchange(0) &&
                   !b.Exchange(0),"Detective bonus exchange");
            Deck(b);
            b=new BattleModel(team:new[]{3,4,8});
            Cast(b,0);
            Cast(b,6);
            var p=Vary(b,5);
            Expect(p.value[3]==57 && p.relay && b.energy==1,"Two witnesses and relay");
            b=new BattleModel(team:new[]{3,4,8});
            Cast(b,3);
            Cast(b,6);
            Expect(Vary(b,5).value[3]==46,"Exclude self from witness count");
            b=WithCard(2,new[]{8,4,5});
            b.units[0].shield=40;
            p=Vary(b,2);
            Expect(p.discharge==32 && p.value[3]==60 && b.units[0].shield==8,"Discharge cap");
            b=new BattleModel(team:new[]{3,10,6});
            Expect(Vary(b,5).value[3]==58,"Distance scaling");
            b=new BattleModel(team:new[]{3,10,6});
            b.units[1].x=-5.6f;
            Expect(Vary(b,5).value[3]==60,"Distance cap");
            b=new BattleModel(team:new[]{11,4,0});
            Cast(b,2); // 在首领脚下放置避雷桩
            int other=b.hand.IndexOf(2);
            Expect(other<0 && b.turretCharges==2,"Fresh tower");
            b=new BattleModel(team:new[]{11,4,0},charms:Flag(Charm.Cannon));
            p=Vary(b,2,3,true,-4.5f,-1.3f);
            Expect(p.value[3]==38 && p.value[5]==12 && p.count==2 && b.turretCharges==0,
                   "Two disjoint circles");
            b=new BattleModel(team:new[]{3,10,6},encounter:4);
            Vary(b,4,3,true,4.8f,.6f);
            Expect(b.intent.decoy && !b.LaserHits(4) && !b.Threatened(0),"Re-aim prism cross");
            b=new BattleModel(team:new[]{7,9,8},encounter:3);
            Cast(b,4);
            Expect(b.intent.blocked,"Before diversion");
            p=Vary(b,2,3,true,5.7f,2.8f);
            Expect(!p.intercept && !b.intent.blocked && b.intent.decoy,"Redirect removes blocker");
            b=new BattleModel(encounter:1);
            int slot=b.hand.IndexOf(3);
            p=b.Plan(slot,3,true,5.8f,-2.8f,true);
            b.Play(p);
            Expect(!p.useful && !b.varied && b.hand.Count==5 && b.energy==4,"No target, no spend");
            p=b.Plan(slot,3,vary:true);
            Expect(b.Exchange(0),"Revoke preview");
            b.Play(p);
            Expect(!b.varied && b.energy==4 && b.hand.Count==5,"Stale variation cancelled");
            Deck(b);
        }
        static void LinkCases()
        {
            var b=new BattleModel(encounter:1);
            int hp=b.units[3].hp, rev=b.Revision, poise=b.poise;
            b.charge=99;
            Expect(!b.CanLink && !b.CastLink() && b.charge==99 && b.Revision==rev,"Link meter");
            b.charge=100;
            b.units[2].hp=0;
            Expect(!b.CastLink() && !b.linkUsed && b.charge==100,"Link requires three living heroes");
            b.units[2].hp=10;
            var p=b.Plan(0,3);
            Expect(p!=null && p.useful,"Valid pre-link preview");
            int add=b.units[4].hp;
            Expect(b.CanLink && b.LinkDamage==128 && b.CastLink(),"Link ready");
            Expect(b.charge==0 && b.linkUsed && b.units[3].hp==hp-128 && b.poise==poise-72 &&
                b.units[4].hp==Math.Max(0,add-50) && b.energy==4 && b.Revision==rev+1,"Link resolution");
            b.Play(p);
            Expect(b.energy==4 && b.hand.Count==5,"Link invalidates an old preview");
            b.charge=100;
            Expect(!b.CastLink() && b.CanUltimate(0) && b.charge==100,"Once per fight, solos remain");
            b=new BattleModel();
            b.charge=100;
            Expect(!b.CastLink() && b.CanUltimate(2),"Other teams unaffected");
            b=new BattleModel(team:new[]{7,3,6},encounter:1,charms:Flag(Charm.Star)|Flag(Charm.Encore));
            b.units[3].mark=1; b.poise=60; b.units[3].hp=285; b.charge=100;
            b.units[0].hp-=16;
            Expect(b.LinkDamage==148 && b.CastLink() && b.units[3].hp==137 && b.units[3].mark==0,
                "Link permutation and marked hit");
            Expect(b.interlude && b.charge==40 && b.units[0].shield==18 && b.poise==0,"Phase, break, charms");
            b.ResolveInterlude(3);
            Expect(!b.interlude && b.units[3].hp==101 && b.linkUsed,"Link to QTE and back");
            b=new BattleModel(encounter:1);
            b.units[3].hp=100; b.charge=100;
            Expect(b.CastLink() && b.won && !b.interlude && !b.CastLink(),"Link finisher");
            b=new BattleModel(encounter:1);
            b.charge=100; b.interlude=true;
            Expect(!b.CastLink() && !b.linkUsed,"No link during QTE");
            // 从正常洗牌开局复现宣传片中的三回合路线。
            b=new BattleModel(seed:3,encounter:1);
            Cast(b,0); Cast(b,3); Cast(b,8); Cast(b,4);
            b.EndTurn(); Cast(b,6);
            Expect(b.CanLink,"Link earned by playing cards");
            b.Ultimate(1);
            Expect(!b.linkUsed && !b.CanLink,"Solo and link share the meter");
            Cast(b,4);
            Expect(b.interlude,"Half health before link");
            b.ResolveInterlude(3); Cast(b,2); b.EndTurn();
            Cast(b,3); Cast(b,7); Cast(b,6);
            Expect(b.round==3 && b.units[3].hp==128 && b.CanLink && b.CastLink() && b.won,
                "Three-round natural link finish");
        }

        static void Examples()
        {
            var b=new BattleModel();
            Cast(b,6);
            Expect(Cast(b,1).count==3,"Gather and slash");
            Cast(b,0);
            b.EndTurn();
            Expect(b.units[3].hp==446 && b.units[0].hp==108 && b.Wedges==0,"Clock opening");
            var card=b.cards[b.hand[0]];
            var plan=b.Plan(0,card.target==0?-1:card.target==1?3:0);
            Expect(plan!=null && plan.useful,"Pre-exchange preview");
            Expect(b.Exchange(1),"Exchange");
            b.Play(plan);
            Expect(b.energy==4 && b.hand.Count==5 && !b.Exchange(0),"Stale preview and exchange count");
            Deck(b);

            b=new BattleModel(encounter:1,expert:true);
            Expect(b.EncoreDamage==16 && b.Threatened(0),"Expert opening");
            Expect(Cast(b,0).surf && b.charge==36,"Ride wave");
            Cast(b,3);
            Expect(Cast(b,8).relay && b.energy==2 && b.EncoreDamage==0,"Relay and cancel");
            var burst=Cast(b,4);
            Expect(burst.value[3]==55 && burst.follow && b.turretCharges==1 &&
                b.units[3].mark==0 && b.charge==76,"Turret and detonation");

            b=new BattleModel(encounter:2);
            Cast(b,0,4);
            Expect(Cast(b,2,4).blossom && b.units[3].mark==1 && b.Regenerate==8,"Rosebud");
            Cast(b,3);
            b.EndTurn();
            Expect(b.units[3].hp==509,"Queen regeneration");

            b=new BattleModel(encounter:3);
            float old=b.units[3].x;
            Expect(Cast(b,4).intercept && b.intent.blocked && b.intent.damage==0,"Interception");
            b.EndTurn();
            Expect(b.units[3].x==old && b.units[0].hp==b.units[0].maxHp,"Cancel charge");
            b=new BattleModel(team:new[]{3,9,8},encounter:3);
            Cast(b,4);
            Expect(!Cast(b,0).intercept && !b.intent.blocked,"Moving the blocker");
            b.EndTurn();
            Expect(b.units[3].x!=old,"Unblocked charge");

            b=new BattleModel(encounter:4);
            Expect(b.LaserHits(4) && b.LaserHits(5) && b.Resistance==8,"Prisms");
            Cast(b,5,4);
            b.EndTurn();
            Expect(b.units[4].hp==8 && b.units[5].hp==18,"Cross beam");

            b=new BattleModel(team:new[]{0,1,9});
            b.units[0].hp=1;
            b.EndTurn();
            Expect(!b.units[0].Alive,"Down");
            Deck(b);
            b.charge=100;
            b.Ultimate(2);
            Expect(b.units[0].Alive && b.units[0].shield==18,"Revive");
            Deck(b);

            b=new BattleModel(charms:Flag(Charm.Hammer)|Flag(Charm.Boots));
            Expect(Cast(b,1).value[3]==42 && b.units[0].shield==8,"Two-cost dash");
            b=new BattleModel(charms:Flag(Charm.Cannon)|Flag(Charm.Seal));
            Expect(Cast(b,3).value[3]==30 && b.units[3].mark>0,"Opening turret");
            Expect(Cast(b,5).value[3]==77 && b.turretCharges==0,"Second follow-up");
            b=new BattleModel(charms:Flag(Charm.Duet)|Flag(Charm.Honey));
            b.units[0].hp=92;
            Cast(b,0);Cast(b,3);Cast(b,6);
            Expect(b.charge==50 && b.units[0].shield==12,"Duet trigger");
            b.EndTurn();
            Expect(b.units[0].hp==100,"Honey recovery");
            b=new BattleModel(charms:Flag(Charm.Star)|Flag(Charm.Encore)|Flag(Charm.Ticket));
            Expect(b.charge==55 && b.Exchange(0) && b.Exchange(0) && b.charge==79,"Ticket");
            b.charge=100;
            b.Ultimate(0);
            Expect(b.charge==20 && b.units[0].shield==18,"Ultimate bonuses");
            Deck(b);

            for(int n=0;n<100;n++)
            {
                var route=new Journey(n%5,new[]{3,6,7},true,false,n);
                Expect(new HashSet<int>(route.route).Count==3,"Different opponents");
                var choices=new HashSet<int>();
                foreach(var group in route.offers) foreach(int reward in group)
                    Expect(choices.Add(reward),"No repeated rewards");
                for(int leg=0;leg<2;leg++)
                {
                    var battle=route.Begin();
                    Expect(!route.Advance(battle,0,0),"No premature reward");
                    battle.units[3].hp=1;
                    Cast(battle,0);
                    int pick=n%3,choice=route.offers[leg][pick];
                    Expect(route.Advance(battle,pick,0) && !route.Advance(battle,pick,0),"Single reward");
                    Expect(route.Begin().Has((Charm)choice),"Keep reward");
                }
                Expect(route.Last,"Final stop");
            }
        }
        public static string Run(int runsPerTeam)
        {
            Examples();
            LinkCases();
            Variations();
            SpecialCases();
            var variants=new HashSet<int>();
            int varied=0;
            int fights=0,actions=0,targets=0,empty=0;
            var used=new HashSet<int>();
            var ultimates=new HashSet<int>();
            var intents=new HashSet<int>();
            var rng=new Random(3228);
            for(int x=0;x<12;x++)
            for(int y=x+1;y<12;y++)
            for(int z=y+1;z<12;z++)
            for(int stage=0;stage<5;stage++)
            for(int mode=0;mode<2;mode++)
            for(int seed=0;seed<runsPerTeam;seed++)
            {
                var ids=new[]{x,y,z};
                int start=seed%3,step=(seed/3)%2+1;
                var team=new[]{ids[start],ids[(start+step)%3],ids[(start+2*step)%3]};
                var b=new BattleModel(seed,team,stage,mode!=0);
                fights++;
                for(int turn=0;turn<200 && !b.won && !b.lost;turn++)
                {
                    if(b.interlude) { b.ResolveInterlude(rng.Next(4)); continue; }
                    Deck(b);
                    intents.Add(b.intent.kind);
                    if(b.charge>=100)
                    {
                        int owner=rng.Next(3);
                        while(!b.CanUltimate(owner)) owner=(owner+1)%3;
                        ultimates.Add(team[owner]);
                        b.Ultimate(owner);
                        continue;
                    }
                    if(b.switches>0 && b.hand.Count>0 && rng.Next(5)==0)
                    {
                        Expect(b.Exchange(rng.Next(b.hand.Count)),"Optional exchange");
                        continue;
                    }
                    bool cast=false;
                    for(int slot=0;slot<b.hand.Count;slot++)
                    {
                        var c=b.cards[b.hand[slot]];
                        int target=c.target==0?-1:c.target==1?3:0;
                        if(c.target==2) while(!b.units[target].Alive) target++;
                        if(!b.CanPlay(slot,target)) continue;
                        if(c.target==1) for(int n=3;n<6;n++)
                        {
                            if(!b.units[n].Alive) continue;
                            Expect(b.Plan(slot,n).hit[n],"Direct target missed "+c.name);
                            targets++;
                        }
                        bool vary=(seed%2)==1 && b.VariationLock(slot)==null && rng.Next(3)!=0;
                        if(vary)
                        {
                            c=b.InSlot(slot,true);
                            target=c.target==0?-1:c.target==1?3:0;
                            if(c.target==2) while(!b.units[target].Alive) target++;
                        }
                        bool free=SkillPlan.GroundSkill(c.shape) && rng.Next(5)==0;
                        var p=b.Plan(slot,target,free,(float)rng.NextDouble()*12-6,(float)rng.NextDouble()*6-3,vary);
                        Expect(p!=null && p.Varied==vary,"Variant planning");
                        int threatened=0;
                        for(int i=0;i<3;i++) if(b.AtRiskAfter(p,i)) threatened|=1<<i;
                        var warn=b.Forecast(p);
                        int expectedDamage=warn.damage;
                        bool spent=b.varied;
                        int energy=b.energy,count=b.hand.Count;
                        bool relay=b.distinct==2 && !b.Used(c.owner);
                        int[] before={b.units[3].hp,b.units[4].hp,b.units[5].hp};
                        b.Play(p);
                        if(!p.useful)
                        {
                            Expect(b.hand.Count==count && b.energy==energy && b.varied==spent,"Invalid play consumed resources");
                            empty++;
                            continue;
                        }
                        Expect(b.hand.Count==count-(p.recover<0?1:0) && b.energy==energy-c.cost+(relay?1:0),"Cost mismatch");
                        if(vary) { variants.Add(3*team[c.owner]+c.id%3); varied++; }
                        Expect(b.varied==(spent || vary),"Shared variation limit");
                        if(!b.won)
                        {
                            Expect(b.intent.damage==expectedDamage,"Warning damage "+stage+" "+c.name);
                            for(int i=0;i<3;i++)
                                Expect((b.Threatened(i) && !b.intent.blocked)==((threatened&(1<<i))!=0),
                                  "Risk preview "+stage+" "+c.name);
                        }
                        Expect(b.units[c.owner].x==p.x && b.units[c.owner].z==p.z,"Landing mismatch");
                        for(int n=3;n<6;n++)
                        {
                            Expect(Math.Max(0,before[n-3]-p.value[n])==b.units[n].hp,"Damage mismatch");
                            Expect(p.hit[n]==(before[n-3]>b.units[n].hp),"Hit list mismatch");
                        }
                        if(!b.won && stage==3 && b.intent.kind==5) Expect(p.intercept==b.intent.blocked,"Intercept mismatch");
                        used.Add(3*team[c.owner]+c.id%3);
                        actions++;
                        cast=true;
                        break;
                    }
                    if(!cast) b.EndTurn();
                    for(int i=0;i<6;i++) for(int j=i+1;j<6;j++)
                    {
                        Unit a=b.units[i],d=b.units[j];
                        if(!a.Alive || !d.Alive) continue;
                        float dx=a.x-d.x,dz=a.z-d.z;
                        Expect(dx*dx+dz*dz>=1.55f,"Unit overlap");
                    }
                }
                Expect(b.won!=b.lost,"No result by action 200");
            }
            Expect(used.Count==36 && ultimates.Count==12 && intents.Count==10,"Coverage mismatch");
            if(runsPerTeam>=6) Expect(variants.Count==36,"Missing variant");
            return "PASS  link=OK  fights="+fights+"  cards="+used.Count+"  ultimates="+ultimates.Count+
                "  intents="+intents.Count+"  casts="+actions+"  directTargets="+targets+"  empty="+empty+
                "  variants="+variants.Count+"  variedCasts="+varied;
        }
    }
}
