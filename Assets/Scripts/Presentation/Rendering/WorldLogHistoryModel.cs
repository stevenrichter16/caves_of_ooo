using System;
using System.Collections.Generic;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    /// <summary>A raw-entry/character identity, separate from viewport row numbers.</summary>
    public readonly struct WorldLogHistoryLine
    {
        public readonly string Text;
        public readonly int EntryIndex, Serial, Tick, CharacterOffset;
        public readonly bool IsHeader;
        public WorldLogHistoryLine(string text,int index,int serial,int tick,int offset,bool header)
        { Text=text;EntryIndex=index;Serial=serial;Tick=tick;CharacterOffset=offset;IsHeader=header; }
    }

    /// <summary>On-demand chronological history in bounded raw-entry windows.
    /// The stored messages remain untouched. Wrap the displayed weapon
    /// name without legacy hand qualifiers, retaining raw character anchors.
    /// Wrapping is proportional to the text of at most16 selected entries;
    /// unchanged/append-only refresh never gathers or rewraps that window.</summary>
    public sealed class WorldLogHistoryModel
    {
        public const int WindowEntries=16;
        static readonly char[] Newlines={'\r','\n'};
        readonly List<MessageLog.Entry> entries=new List<MessageLog.Entry>(WindowEntries);
        readonly List<WorldLogHistoryLine> lines=new List<WorldLogHistoryLine>();
        IReadOnlyList<WorldLogHistoryLine> visible=Array.Empty<WorldLogHistoryLine>();
        readonly List<int> pageStarts=new List<int>();
        int width,rows,page,start,end,total;
        long revision,generation;
        bool opened;
        public WorldLogHistoryModel(int width=52,int pageRows=26){this.width=Clamp(width,8,72);rows=Clamp(pageRows,1,40);}
        public IReadOnlyList<WorldLogHistoryLine> VisibleLines=>visible;
        internal bool IsTurnDivider(WorldLogHistoryLine line)
        {
            // A matching line within a longer message is still ordinary prose.
            int index = line.EntryIndex - start;
            return !line.IsHeader && index >= 0 && index < entries.Count
                && line.Text == entries[index].Text && SidebarTextFormatter.IsStoredTurnDivider(line.Text);
        }
        public int FirstEntryIndex=>start;
        public int EndEntryIndex=>end;
        public int TotalEntries=>total;
        public int NewerEntryCount=>Math.Max(0,total-end);
        public int TopEntryIndex=>visible.Count>0?visible[0].EntryIndex:-1;
        public int TopCharacterOffset=>visible.Count>0?visible[0].CharacterOffset:0;
        public int BuildCount {get;private set;}
        public int LastReadCount {get;private set;}
        public bool HasOlder=>page>0||start>0;
        public bool HasNewer=>page+1<pageStarts.Count||end<total;
        public void Open(){opened=true;Latest();}
        public void Oldest(){opened=true;Load(0,false);}
        public void Latest(){opened=true;Load(Math.Max(0,MessageLog.Count-WindowEntries),true);}
        public bool Refresh()
        {
            if(!opened)return false;
            if(generation!=MessageLog.HistoryGeneration){Latest();return true;}
            if(revision==MessageLog.Revision)return false;
            revision=MessageLog.Revision;int count=MessageLog.Count;bool changed=count!=total;total=count;return changed;
        }
        public bool Older()
        {
            Refresh();
            if(page>0){page--;SelectVisible();return true;}
            if(start<=0)return false;
            Load(Math.Max(0,start-WindowEntries),true,start);return true;
        }
        public bool Newer()
        {
            Refresh();
            if(page+1<pageStarts.Count){page++;SelectVisible();return true;}
            if(end>=total)return false;
            Load(end,false);return true;
        }
        public void Resize(int newWidth,int newRows)
        {
            Refresh();newWidth=Clamp(newWidth,8,72);newRows=Clamp(newRows,1,40);
            if(width==newWidth&&rows==newRows)return;
            int anchor=TopEntryIndex,character=TopCharacterOffset;bool header=visible.Count>0&&visible[0].IsHeader;
            width=newWidth;rows=newRows;if(!opened)return;Wrap();
            int top=0;
            for(int i=0;i<lines.Count;i++)
            {
                var line=lines[i];if(line.EntryIndex!=anchor)continue;
                if(header&&line.IsHeader){top=i;break;}
                if(!line.IsHeader&&line.CharacterOffset<=character)top=i;
            }
            Paginate(top);
            SelectVisible();
        }
        void Load(int requested,bool last,int? limit=null)
        {
            total=MessageLog.Count;start=Clamp(requested,0,total);
            int count=Math.Min(WindowEntries,(limit??total)-start);
            LastReadCount=MessageLog.CopyEntryRange(start,Math.Max(0,count),entries);end=start+entries.Count;
            revision=MessageLog.Revision;generation=MessageLog.HistoryGeneration;Wrap();
            Paginate();
            if(!last)page=0;
            SelectVisible();
        }

        // Fill the newest page from the bottom. Both directions must use the same
        // boundaries, including the short first page. A resize keeps its reading anchor.
        void Paginate(int? anchor=null)
        {
            int top=anchor??Math.Max(0,lines.Count-rows);
            pageStarts.Clear();
            for(int i=top;i>0;i-=rows)pageStarts.Add(i);
            pageStarts.Add(0);
            pageStarts.Reverse();
            page=pageStarts.Count-1;
            for(int i=top+rows;i<lines.Count;i+=rows)pageStarts.Add(i);

            // An older 16-entry window can start with the final divider of
            // the previous turn. Bring at least one actual line onto its
            // short first page when it fits. Preserve every row and resize anchor.
            if (pageStarts.Count > 1 && pageStarts[1] != anchor)
            {
                int body = 0;
                while (body < rows && (lines[body].IsHeader || IsTurnDivider(lines[body]))) body++;
                if (body < rows && pageStarts[1] <= body) pageStarts[1] = body + 1;
                // Bring back a lone final line too. Longer continuations and
                // the rest of the latest page should stay where they are.
                int cut = pageStarts[1];
                int limit = pageStarts.Count > 2 ? pageStarts[2] : lines.Count;
                if (cut < rows && cut + 1 < limit && lines[cut - 1].EntryIndex == lines[cut].EntryIndex
                    && lines[cut + 1].EntryIndex != lines[cut].EntryIndex) pageStarts[1]++;
            }
        }
        void Wrap()
        {
            BuildCount++;lines.Clear();
            for(int i=0;i<entries.Count;i++)
            {
                var entry=entries[i];int index=start+i;
                // The previous window already showed that turn. When only
                // its closing rule remains, keep the rule without an empty heading.
                bool tail = i == 0 && start > 0 && entries.Count > 1 && entries[1].Tick != entry.Tick
                    && SidebarTextFormatter.IsStoredTurnDivider(entry.Text);
                if(!tail && (i==0||entries[i-1].Tick!=entry.Tick))
                {
                    string label="Tick "+entry.Tick;
                    for(int offset=0;offset<label.Length;offset+=width)
                        lines.Add(new WorldLogHistoryLine(label.Substring(offset,Math.Min(width,label.Length-offset)),index,entry.Serial,entry.Tick,0,true));
                }
                string raw=entry.Text??string.Empty;
                string text=CombatLogView.WorldText(raw);
                int removed=raw.Length-text.Length;
                int slot=removed>0 ? raw.IndexOf(" [", StringComparison.Ordinal)+2 : int.MaxValue;
                int RawOffset(int at) => at>=slot ? at+removed : at;
                int paragraph=0;
                while(true)
                {
                    int end=text.IndexOfAny(Newlines,paragraph);if(end<0)end=text.Length;
                    if(paragraph==end)AddLine("",RawOffset(paragraph),index,entry);
                    for(int position=paragraph;position<end;)
                    {
                        int length=Math.Min(width,end-position);
                        if(position+length<end)
                        {int space=text.LastIndexOf(' ',position+length-1,length);if(space>position)length=space-position+1;}
                        AddLine(text.Substring(position,length),RawOffset(position),index,entry);position+=length;
                    }
                    if(end==text.Length)break;
                    paragraph=end+1;if(text[end]=='\r'&&paragraph<text.Length&&text[paragraph]=='\n')paragraph++;
                }
            }
        }
        void AddLine(string text,int offset,int index,MessageLog.Entry entry)
        {lines.Add(new WorldLogHistoryLine(text,index,entry.Serial,entry.Tick,offset,false));}
        void SelectVisible()
        {
            int top=pageStarts[page];
            int limit=page+1<pageStarts.Count?pageStarts[page+1]:lines.Count;
            var copy=new WorldLogHistoryLine[limit-top];
            for(int i=0;i<copy.Length;i++)copy[i]=lines[top+i];visible=Array.AsReadOnly(copy);
        }
        static int Clamp(int value,int minimum,int maximum)=>Math.Max(minimum,Math.Min(maximum,value));
    }
}
