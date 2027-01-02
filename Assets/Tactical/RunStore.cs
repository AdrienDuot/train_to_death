using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Tactical
{
    [Serializable]
    public class RunCommand
    {
        public string action;
        public int car, q, r, value;
    }

    [Serializable]
    public class RunData
    {
        public Rules rules;
        public List<RunCommand> commands = new List<RunCommand>();
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int dna;
        public bool hullUnlocked;
        public bool gastricUnlocked;
        public RunData run;
    }

    public static class RunStore
    {
        static readonly string PathName = Path.Combine(Application.persistentDataPath,"train-to-death.json");
        public static SaveData Data { get; private set; }
        public static string Error { get; private set; }

        public static bool Load()
        {
            if (Data!=null) return true;
            try
            {
                if (!File.Exists(PathName)) { Data=new SaveData(); return true; }
                var data=JsonUtility.FromJson<SaveData>(File.ReadAllText(PathName));
                if (data==null || data.version!=1 || data.dna<0 ||
                    data.run!=null && (data.run.rules==null || data.run.commands==null))
                    throw new InvalidDataException("Version ou contenu de sauvegarde invalide.");
                Data=data;
                return true;
            }
            catch (Exception ex) { Error=ex.Message; return false; }
        }

        public static bool Save()
        {
            try
            {
                string temp=PathName+".tmp";
                File.WriteAllText(temp,JsonUtility.ToJson(Data,true));
                if (File.Exists(PathName)) File.Replace(temp,PathName,null);
                else File.Move(temp,PathName);
                Error=null;
                return true;
            }
            catch (Exception ex) { Error=ex.Message; return false; }
        }

        public static bool Start(Rules source)
        {
            var previous=Data.run;
            Data.run=new RunData {rules=JsonUtility.FromJson<Rules>(JsonUtility.ToJson(source))};
            if (Data.hullUnlocked) Data.run.rules.engine+=3;
            Data.run.rules.gastricEnabled=Data.gastricUnlocked;
            if (Save()) return true;
            Data.run=previous;
            return false;
        }

        public static bool Unlock(bool hull)
        {
            int price=hull ? 5 : 8;
            if (Data.dna<price || (hull ? Data.hullUnlocked : Data.gastricUnlocked)) return false;
            Data.dna-=price;
            if (hull) Data.hullUnlocked=true; else Data.gastricUnlocked=true;
            if (Save()) return true;
            Data.dna+=price;
            if (hull) Data.hullUnlocked=false; else Data.gastricUnlocked=false;
            return false;
        }

        public static Battle Replay(RunData data)
        {
            var battle=new Battle(data.rules);
            foreach (var cmd in data.commands)
            {
                bool valid;
                switch (cmd.action)
                {
                    case "fire": valid=battle.Fire(cmd.car,new Hex(cmd.q,cmd.r),(BallistaSkill)cmd.value); break;
                    case "reward": valid=battle.ChooseUpgrade(cmd.value,cmd.car); break;
                    case "wagon": valid=battle.UpgradeWagon(cmd.car); break;
                    case "ultimate": valid=battle.UseUltimate(); break;
                    case "turn":
                        valid=battle.State==Phase.Planification && battle.PendingRewards==0;
                        if (valid) foreach (var phase in battle.Resolve()) { }
                        break;
                    default: valid=false; break;
                }
                if (!valid) throw new InvalidDataException("La sauvegarde ne peut pas être rejouée avec cette version.");
            }
            return battle;
        }

        public static bool Record(RunCommand command)
        {
            Data.run.commands.Add(command);
            if (Save()) return true;
            Data.run.commands.RemoveAt(Data.run.commands.Count-1);
            return false;
        }

        public static bool Finish(Battle battle)
        {
            var run=Data.run;
            int old=Data.dna;
            Data.dna+=Math.Max(1,(battle.Head-battle.DepartureIndex)/3)+(battle.State==Phase.Victoire ? 5 : 0);
            Data.run=null;
            if (Save()) return true;
            Data.dna=old;
            Data.run=run;
            return false;
        }
    }
}
