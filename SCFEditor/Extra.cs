using System;
using System.Collections.Generic;
using System.Text;

namespace TitanEditor
{
    class Extra
    {
        // A running GameServer may overwrite an editor save when a player logs out.
        internal static void EditOffline(string account, Action<DBLite> change)
        {
            DBLite.dbMu.ExecuteTransaction(delegate(DBLite db)
            {
                db.Read("SELECT memb_guid FROM MEMB_INFO WHERE memb___id=? FOR UPDATE", account);
                if (!db.Fetch()) throw new InvalidOperationException("This account no longer exists.");
                db.Close();
                db.Read("SELECT ConnectStat FROM MEMB_STAT WHERE memb___id=? FOR UPDATE", account);
                bool online = db.Fetch() && db.GetAsInteger("ConnectStat") != 0;
                db.Close();
                if (online) throw new InvalidOperationException("Log this game account out before editing.");
                change(db);
            });
        }

        internal static void DeleteCharacter(string account, string character)
        {
            EditOffline(account, delegate(DBLite db) { RemoveCharacter(db, account, character); });
        }

        private static void RemoveCharacter(DBLite db, string account, string character)
        {
            if (db.ExecuteRequired("DELETE FROM `Character` WHERE AccountID=? AND Name=?", account, character) != 1)
                throw new InvalidOperationException("This character no longer belongs to the selected account.");
            db.ExecuteRequired("DELETE FROM SCFS5Quest WHERE AccountID=? AND Name=?", account, character);
            db.ExecuteRequired("DELETE FROM Titan_Rewards WHERE AccountID=? AND Name=?", account, character);
            db.ExecuteRequired("DELETE FROM CharPreview WHERE Name=?", character);
            db.ExecuteRequired("DELETE FROM OptionData WHERE Name=?", character);
            db.ExecuteRequired("DELETE FROM OfficialHelper WHERE Name=?", character);
            // Mail sent to other characters stays in their own inboxes.
            db.ExecuteRequired("DELETE m FROM T_FriendMail m JOIN T_FriendMain p ON m.GUID=p.GUID WHERE p.Name=?", character);
            db.ExecuteRequired("DELETE f FROM T_FriendList f JOIN T_FriendMain p ON f.GUID=p.GUID OR f.FriendGuid=p.GUID WHERE p.Name=?", character);
            db.ExecuteRequired("DELETE f FROM T_WaitFriend f JOIN T_FriendMain p ON f.GUID=p.GUID OR f.FriendGuid=p.GUID WHERE p.Name=?", character);
            db.ExecuteRequired("DELETE FROM T_FriendMain WHERE Name=?", character);
            db.ExecuteRequired("DELETE FROM T_CGuid WHERE Name=?", character);
            for (int i = 1; i <= 5; i++)
                db.ExecuteRequired("UPDATE AccountCharacter SET GameID" + i + "=NULL WHERE Id=? AND GameID" + i + "=?", account, character);
            db.ExecuteRequired("UPDATE AccountCharacter SET GameIDC=NULL WHERE Id=? AND GameIDC=?", account, character);
        }

        internal static void DeleteAccount(string account)
        {
            EditOffline(account, delegate(DBLite db)
            {
                List<string> characters = new List<string>();
                db.Read("SELECT Name FROM `Character` WHERE AccountID=? FOR UPDATE", account);
                while (db.Fetch()) characters.Add(db.GetAsString("Name"));
                db.Close();
                foreach (string character in characters) RemoveCharacter(db, account, character);
                db.ExecuteRequired("DELETE FROM AccountCharacter WHERE Id=?", account);
                db.ExecuteRequired("DELETE FROM warehouse WHERE AccountID=?", account);
                db.ExecuteRequired("DELETE FROM ExtendedWarehouse WHERE AccountID=?", account);
                db.ExecuteRequired("DELETE FROM BotPet WHERE AccountID=?", account);
                db.ExecuteRequired("DELETE FROM MEMB_STAT WHERE memb___id=?", account);
                db.ExecuteRequired("DELETE FROM MEMB_INFO WHERE memb___id=?", account);
            });
        }

        internal static byte[] FromHex(string hex)
        {
            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.Substring(2 * i, 2), 16);
            return bytes;
        }

        public struct Find
        {
            public string AccountID;
            public string Character;
        };
        public static Find FindResult = new Find();
    }
}
