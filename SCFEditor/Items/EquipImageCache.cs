using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace TitanEditor
{
    public class EquipImageCache
    {
        private static readonly EquipImageCache instance = new EquipImageCache();
        public static EquipImageCache Instance { get { return instance; } }
        private readonly Dictionary<string,EquipItem> cache = new Dictionary<string,EquipItem>();

        public EquipItem getItemByCodeType(string codeType)
        {
            EquipItem item;
            if (cache.TryGetValue(codeType,out item)) return item;
            DBLite db=DBLite.mdb;
            try
            {
                db.Read("SELECT [UniQue],[Name],[Hand],[Type],[Wide],[High],[DW],[DK],[ELF],[MG],[DL],[SU],[RF],[Pic] FROM [MuItem] WHERE [UniQue]=? AND [Type]=?",
                    EquipItem.getItemCode(codeType),(int)EquipItem.getItemType(codeType));
                if (!db.Fetch()) item=EquipItem.UnknownItem;
                else
                {
                    int professions=0;
                    string[] columns={"DW","DK","ELF","MG","DL","SU","RF"};
                    for (int i=0;i<columns.Length;i++)
                        if (db.GetAsInteger(columns[i])!=0) professions |= 1 << i;
                    item=new EquipItem(db.GetAsInteger("UniQue"),db.GetAsString("Name"),db.GetAsInteger("Hand"),
                        db.GetAsInteger("Type"),db.GetAsInteger("Wide"),db.GetAsInteger("High"),professions);
                    item.Img=EquipItem.UnknownItem.Img;
                    byte[] picture=db.GetAsBinary("Pic");
                    if (picture!=null && picture.Length>0)
                    {
                        try
                        {
                            using (MemoryStream stream=new MemoryStream(picture))
                            using (Image image=Image.FromStream(stream))
                                item.Img=new Bitmap(image);
                        }
                        catch (ArgumentException) { /* Display the fallback image for an unreadable catalog picture. */ }
                    }
                }
            }
            finally { db.Close(); }
            cache.Add(codeType,item);
            return item;
        }
    }
}
