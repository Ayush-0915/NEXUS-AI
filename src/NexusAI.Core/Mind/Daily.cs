using System.Globalization;
using System.Text.RegularExpressions;

namespace NexusAI.Core.Mind;

/// <summary>The things people say to a computer all day: volume, windows, videos, files, timers. Kept apart from work commands, read first.</summary>
static class Daily
{
    const string N = @"(?:\d+(?:\.\d+)?|an?|half an?|half|one|two|three|four|five|six|seven|eight|nine|ten|fifteen|twenty|thirty|forty|forty[- ]five|sixty|ninety|ek|do|teen|char|paanch|panch|das|pandrah|bees|tees|aadhe?|एक|दो|तीन|चार|पाँच|पांच|दस|पंद्रह|बीस|तीस|आधा|आधे)";
    const string Unit = @"(?:seconds?|secs?|minutes?|mins?|minat|hours?|hrs?|ghante|ghanta|सेकंड|मिनट|घंटे|घंटा)";
    const string Do = @"( karo| kar do| kar de| kar dena| karna| kijiye| kar| करो| कर दो| कर दे| कर देना| करना| कर दीजिए| कीजिए| कर)?";
    // "Off" also belongs to switches, which are not windows.
    const string Thing = @"(?:(?:turn|switch) |mode|wi-?fi|bluetooth|mic|microphone|camera|sound|volume|awaa?z|screen|display|pc|computer|laptop|system|lights?|night|dark|मोड|वाई-?फाई|ब्लूटूथ|माइक|कैमरा|आवाज़?|साउंड|स्क्रीन|पीसी|कंप्यूटर|कम्प्यूटर|लैपटॉप|सिस्टम|लाइट)|.*(?:mode|मोड|[sS]haringan|शेरिंगन|शारिंगन)";
    const string End = @"( please| na| ज़रा)?[.!?।]*$";
    const string Rel = $@"(?<!\w)(?:in|after) (?:about )?{N} {Unit}(?!\w)|(?<!\w){N} {Unit} (?:baad|mein|me|later|from now|में|बाद)(?!\w)";
    const string Clock = @"(?<!\w)\d{1,2}(?::\d\d)? ?(?:am|pm|a\.m\.|p\.m\.|baje|बजे|o'?clock)|(?<!\w)at \d{1,2}(?::\d\d)?(?!\w)";
    const string Kind = @"file|document|folder|pdf|photo|picture|image|spreadsheet|sheet|presentation|doc";

    /// <summary>Checked before everything else. Each pattern covers a whole sentence, so none can swallow a longer request.</summary>
    public static readonly (string, string)[] First =
    [
        ("rest", $@"^(band ho ja\w*|बंद हो जा\S*|stop listening|don't listen|go to sleep|so ja\w*|सो जा\S*|sunna band|सुनना बंद|that'?s all|bas itna hi|बस इतना ही){Do}{End}"),
        ("mic.mute", $@"^(?:(?:ok|okay|hey|arre|अरे)[, ]+)?(wait|wait a (?:second|sec|minute|min|moment|bit)|hold on(?: a (?:second|sec|minute|min|moment|bit))?|mute (?:the |my |your )?(?:mic|microphone)|pause listening|ek (?:second|sec|minute|min)|thoda ruko|एक (?:सेकंड|मिनट)|थोड़ा रुको|माइक म्यूट|माइक बंद){Do}{End}"),
        ("stop", $@"^((wait|no|ok|okay|hey|arre|अरे)[, ]+)?(stop|stop it|stop that|stop scrolling|ruko|ruk jao|रुको|रुक जाओ)( now)?{End}|^(cancel|stop|abort) (everything|all( of it)?|it all|all that|sab|sab kuch){End}|^(sab|sab kuch|सब|सब कुछ) (cancel|roko|rok do|रोको|रोक दो){Do}{End}"),
        ("volume", $@"^(it'?s|it is|that'?s|this is|the (music|sound|volume|video) is)( far| way| much| a bit| a little)* too (?<dir>loud|quiet|soft)( in here| here| now| for a call| for me)*{End}|^(turn|bring|put) (the |my )?(volume|sound|music|it) (?<dir>up|down)( a (bit|little)| some)?( by (?<by>\d+)( ?%| percent)?)?{End}|^(turn|bring) (?<dir>up|down) (the |my )?(volume|sound|music)( a (bit|little))?{End}|^(the )?(volume|sound) (?<dir>up|down)( a (bit|little))?( by (?<by>\d+)( ?%| percent)?)?{End}|^(?<dir>increase|raise|reduce|lower|decrease|slow(?: down)?) (the |my )?(?:system |pc |laptop |computer )?(volume|sound)(?: (?:of|on) (?:the |my )?(?:system|pc|laptop|computer))?( a (bit|little))?( by (?<by>\d+)( ?%| percent)?)?{End}"
            + $@"|^(set |put |make |keep |change )?(the |my )?(volume|sound) (to |at |ko |level )?(?<set>\d{{1,3}})( ?%| percent| par| pe)*{Do}{End}|^(?<dir>mute|unmute) (the |my )?(sound|volume|audio|computer|pc|speakers?){End}|^(make it )?(a (bit|little) )?(?<dir>louder|quieter|softer){End}"
            + $@"|^(awaa?z|aawa?az|volume|sound) (ko )?(thod[aie] )?(si )?(aur )?(?<dir>kam|badhao|badha|zyada|tez|dheere|dheemi|band|full){Do}( do)?{End}|^(आवाज़|आवाज|वॉल्यूम|साउंड) (को )?(थोड़[ाीे] )?(सी )?(और )?(?<dir>कम|बढ़ाओ|बढ़ा|तेज़|तेज|ज़्यादा|ज्यादा|धीमी|बंद|फुल){Do}( दो)?{End}|^(what('?s| is) the |current )?volume( level)?( kitna hai)?{End}"),
        ("brightness", $@"^(it'?s|it is|the screen is|my screen is)( way| far| much| a bit| a little)* too (?<dir>bright|dark)( in here| here| now| for me)*{End}|^(turn|bring|put) (the |my )?(screen )?brightness (?<dir>up|down)( a (bit|little)| some)?( by (?<by>\d+)( ?%| percent)?)?{End}|^(the |my )?(screen )?brightness (?<dir>up|down)( a (bit|little))?( by (?<by>\d+)( ?%| percent)?)?{End}|^(?<dir>increase|raise|reduce|lower|decrease) (the |my )?(screen )?brightness( a (bit|little))?( by (?<by>\d+)( ?%| percent)?)?{End}|^(set |put |make |keep |change )?(the |my )?(screen )?brightness (to |at |ko |level )?(?<set>\d{{1,3}})( ?%| percent| par| pe)*{Do}{End}|^(?<dir>dim|darken|brighten) (the |my )?(screen|display)( a (bit|little))?{End}|^make (the |my )?(screen|display) (?<dir>brighter|dimmer|darker)( a (bit|little))?{End}|^(brightness|screen brightness|स्क्रीन ब्राइटनेस|ब्राइटनेस) (ko |को )?(thod[aie] )?(si )?(aur )?(?<dir>kam|badhao|badha|zyada|full|max|min|low|dim|कम|बढ़ाओ|बढ़ा|ज़्यादा|ज्यादा|फुल|डिम){Do}( दो| do)?{End}|^(what('?s| is) (the |my )?|current )?(screen )?brightness( level)?( kitni hai| kitna hai)?{End}|^(ब्राइटनेस|स्क्रीन ब्राइटनेस) (कितनी|कितना) है{End}"),
        ("media.skip", $@"^(play )?(the )?(?<next>next|skip)( the| this| to the next)?( song| track| video| one)?( chalao| lagao| karo| play karo)?{End}|^(play )?(the )?(?<prev>previous|last)( song| track)( chalao| lagao| play karo)?{End}|^(skip|jump|go|fast[- ]?forward|seek|move) (?<fwd>forward |ahead )?(by )?(?<n>{N}) (?<unit>{Unit})( forward| ahead| aage)?{End}|^(rewind|go back|skip back|jump back|back) (by )?(?<n>{N}) (?<unit>{Unit})(?<back>){End}|^(?<n>{N}) (?<unit>{Unit}) ((?<back>peeche|piche|पीछे)|(?<fwd>aage|आगे)){Do}( jao| जाओ)?{End}|^(agla|agli|अगला|अगली) (gaana|gana|song|गाना)(?<next>)( lagao| chalao| लगाओ| चलाओ)?{End}"),
        ("media.pause", $@"^(?<hold>pause|hold)( it| that| this| the| my)?( video| music| song| playback| song)?( for (a|one) (second|minute|sec|moment|bit)| now)?{End}|^(?<play>play|resume|unpause|continue)( it| this| that| the video| the music| the song| playing| watching| video| music| playback)( again)?{End}|^(?<play>play|unpause){End}|^(video|music|gaana|gana|song) (?<hold>roko|rok do|pause){Do}{End}|^(video|music|gaana|gana) (?<play>chalao|chala do|play|wapas chalao){Do}{End}|^(वीडियो|गाना|म्यूजिक|म्यूज़िक|video|music) (को )?((?<hold>रोको|रोक दो|पॉज़|पॉज|pause)|(?<play>चलाओ|चला दो|प्ले)){Do}{End}"),
        ("youtube.favorite", $@"^(my |the )?(favou?rite|fav) (youtube )?channel( name)?( is| =| hai|:) (?<channel>.+?){End}|^(mera|meri|मेरा) (favou?rite|fav|pasandida|फेवरेट|पसंदीदा) (youtube )?(channel|चैनल) (?<channel>.+?) (hai|है){End}|^(set|save|remember) (?<channel>.+?) as my (favou?rite|fav) (youtube )?channel{End}"),
        ("youtube", $@"^(open youtube (and|aur|,) (then )?)?(play|show|open|start|watch)( me)? (the |my |a )?(?<new>latest|newest|last|most recent|new|recent)( youtube)? (video|upload|episode|short)s?( of| from| by| on) (the )?(?<channel>.+?)( on youtube)?{End}|^(open youtube (and|aur|,) (then )?)?(play|show|open|start|watch)( me)? (?<channel>.+?)'s (?<new>latest|newest|last|new|recent)( youtube)? (video|upload|episode){End}"
            + $@"|^(?<channel>.+?) (ka|ki|का|की) (?<new>latest|naya|nayi|new|recent|लेटेस्ट|नया|नई|नयी) (video|वीडियो)( youtube (par|pe|पर))?( chalao| chala do| lagao| laga do| dikhao| play karo| kholo| चलाओ| चला दो| लगाओ| दिखाओ)+{End}|^open youtube (and|aur|,) (then )?(play|start|watch) (?<q>.+?){End}|^(play|start|watch) (?<q>.+?) (on|from|in) youtube{End}|^youtube (par|pe|पर) (?<q>.+?) (chalao|chala do|lagao|laga do|play karo|चलाओ|चला दो|लगाओ){End}"),
        ("remind.list", $@"^(show |list |what are |any )?(me )?(my |the )?(active |pending )?(timers?|reminders?|alarms?)( left| set)?{End}|^(?<cancel>cancel|stop|delete|remove|clear) (?<all>all )?(the |my )?(?<all>all )?(last |current )?(timers?|reminders?|alarms?){End}|^(timer|alarm|reminder) (?<cancel>band|cancel|hatao|hata do){Do}{End}|^how (long|much time)( is)? (left|remaining)( on| in)?( the| my)? timer{End}|^(what|which) (timers?|reminders?|alarms?) (do i have|are (set|active|running))( set)?{End}"),
        ("remind", $@"^(set |start |put )?(a |an |the )?(?<timer>timer|alarm) (for |of |at |in )(?<rest>.+)$|^(set |start |put )?(a |an )?{N}[ -]{Unit} (ka |का )?(?<timer>timer|alarm|टाइमर|अलार्म)( lagao| laga do| set karo| start karo| लगाओ| लगा दो)?{End}|^(?<wake>wake) me( up)? (at|in|after) .+$|^(remind me|mujhe yaad dila\w*|yaad dila\w*|मुझे याद दिला\S*|याद दिला\S*)(?=.*(?:{Rel}|{Clock})).+$|^(?=.*(?:{Rel}|{Clock})).+?(yaad dila\w*( dena| do)?|याद दिला(ना|ओ)?( देना| दो)?)(?!\w).*$"),
        ("window", $@"^(?<op>show)( me)? (the |my )?desktop{End}|^(?<op>minimi[sz]e) (everything|all( windows)?){End}"),
        ("file.open", $@"^(?:open|show|play)( me)? (the |my )?(?<latest>latest|last|newest|most recent|recent) (?<thing>recording|footage|clip|screenshot|download|downloaded file|photo|picture){End}|^(i (meant|want|wanted) |open |play |show( me)? )(the )?(?<when>yesterday|today)('s)? (?<thing>recording|footage|clip|screenshot|download){End}|^(open|show|play)( me)? (the )?(?<thing>recording|footage|clip|screenshot) (from|of) (?<when>yesterday|today){End}"
            + $@"|^(open|show|go to)( me)? (the |my )?(?<folder>downloads?|documents?|desktop|screenshots?|recordings?|pictures?|photos?|videos?|music)( folder| directory){End}|^(open|show|go to)( me)? (the |my )?(?<folder>downloads|documents|desktop|recordings|screenshots){End}|^(?<folder>downloads?|documents?|desktop|recordings?) (folder )?(kholo|khol do|खोलो|खोल दो){End}"
            + $@"|^(open|show)( me)? (the |my )?(?:{Kind}) (called |named )?(?<name>.{{2,}}?){End}|^(open|show)( me)? (the |my )?(?<name>(?!it$|this$|that$).{{2,}}?) (?:{Kind}){End}|^(?<name>.{{2,}}?) (wali |wala |वाली |वाला )?(?:file|folder|pdf|फाइल|फ़ाइल|फोल्डर) (kholo|khol do|खोलो|खोल दो){End}|^(kal|aaj) (wali|ki) recording (?<thing>)(kholo|khol do|chalao|play karo){End}"),
        ("shot.find", $@"^(?:find|search|look for|locate|show|open)(?: me)?(?: the| my)? screenshots?(?: (?:with|showing|containing|about|for|having|that (?:says|shows|has))) (?<q>.+?){End}"
            + $@"|^(?:search|scan)(?: my)? screenshots? for (?<q>.+?){End}"
            + $@"|^(?<q>.+?) (?:wala|wali|वाला|वाली) (?:screenshot|स्क्रीनशॉट) (?:dhundo|dhoondo|dhundho|kholo|dikhao|ढूंढो|खोलो|दिखाओ){End}"),
        ("file.find", $@"^(find|locate|search for|look for|where('?s| is)) (me )?(the |my |a )?(?:{Kind}) (called |named |about )?(?<name>.{{2,}}?){End}|^(find|locate|look for|where('?s| is)) (me )?(the |my )?(?<name>.{{2,}}?) (?:{Kind}){End}|^(?<name>.{{2,}}?) (wali |wala )?(?:file|folder|pdf|फाइल|फ़ाइल) (dhundo|dhoondo|dhundho|kahan hai|kaha hai|ढूंढो|ढूँढो|कहाँ है|कहां है){End}"),
        ("refer", $@"^(open|play|show|start|choose|pick)( me)? (?<n>it|that|this|that one|this one|that file|that video){End}|^(no[, ]+)?(i (meant|want) |open |play |show( me)? |try |choose |pick )?(the )?(?<n>first|second|third|fourth|fifth|1st|2nd|3rd|4th|5th|last|other|next|previous|another) (one|file|video|result|recording|channel){End}|^(no[, ]+)?(open|play|show|choose|pick) (number )?(?<n>one|two|three|four|five|[1-5]){End}|^(nahi[, ]+)?(?<n>pehla|pehli|doosra|doosri|dusra|dusri|teesra|teesri|agla|पहला|पहली|दूसरा|दूसरी|तीसरा|तीसरी) (wala|wali|वाला|वाली)?( video| file| one)?( kholo| chalao| khol do| chala do| dikhao| खोलो| चलाओ)?{End}"),
        ("look", $@"^(what (do|can) you see|what('?s| is) on (my |the )?screen|look at (my |the |this )?(screen|window|page)|can you see (my |the |this )?screen|read (my |the |this )?(screen|page|window)|see my screen)( now| right now)?{End}|^(meri |मेरी )?(screen|स्क्रीन) (par |pe |पर |पे )?(kya (hai|dikh raha hai|dikhta hai)|dekho|dekh|देखो|देख|क्या (है|दिख रहा है)){End}|^(tumhe|tujhe|तुम्हें|तुझे) kya dikh raha hai{End}"),
        ("pick", $@"^(open |ओपन )?(the |woh |wo |vo |वो |वह |jo )?(?<q>.{{3,}}?) (wala|wali|वाला|वाली) (?<kind>video|vidio|clip|short|link|वीडियो|विडियो|लिंक)( ko| को)? ?(play|open|click|chala\w*|khol\w*|laga\w*|प्ले|ओपन|क्लिक|चला\S*|खोल\S*|लगा\S*)( kar\w*| कर\S*| do| de| दो| दे| दीजिए)*{End}|^(?<verb>play|open|watch|start)( me)? (the |that |this )(?<q>.{{3,}}?) (?<kind>video|clip|short|link)( (on|from) (the |my )?(screen|page)| here)?{End}"),
        ("continue", $@"^(please )?(continue|carry on|go on|keep going|proceed|finish it|finish that|jaari rakho|aage badho|karte raho|जारी रखो|आगे बढ़ो|करते रहो)( with)?( what you were doing| with that| from there| where you (left off|stopped)| that task| the task| the rest)?{End}"),
        ("scroll", $@"^(keep|start|auto)[- ]?(?<keep>scrolling|scroll)( (?<dir>up|down))?( slowly| please)?{End}|^scroll( down| up)? (until|till) (you see |you find |i see )?(the )?(?<until>.+?){End}|^(khud|apne aap|खुद|अपने आप)( se| से)? (?<keep>scroll|स्क्रॉल)( karte raho| karte ja\w*| करते रहो| करते जाओ)?{Do}{End}|^(scroll|स्क्रॉल) (?<keep>karte raho|karte ja\w*|करते रहो|करते जाओ){End}|^(page |पेज )?(scroll|स्क्रॉल)( the page| karo| kar do| kar| karna| करो| कर दो| कर| करना)?{End}|^(thoda |थोड़ा )?(aur |और )?(?<dir>neeche|niche|upar|uper|नीचे|ऊपर) (ki taraf |की तरफ )?(scroll|स्क्रॉल)?( karo| kar do| kar| करो| कर दो| कर)?{End}|^(scroll|page)( the page)? (?<dir>up|down)( a (?<bit>bit|little)| more| again)?{End}|^(scroll|go) (to |all the way to )(the )?(?<dir>top|bottom)( of the page)?{End}|^scroll (all the way )?(?<dir>up|down) to the (?<end>top|bottom){End}|^(thoda )?(?<dir>neeche|niche|upar|uper|नीचे|ऊपर)( scroll| स्क्रॉल)?( jao| जाओ)?{Do}{End}|^scroll{Do} (?<dir>neeche|niche|upar|नीचे|ऊपर){End}"),
        ("followup", $@"^(?:please )?(?<act>copy) (?:(?:that|this|the|your)(?: (?:last|previous))? (?:answer|reply|response)|that|what you (?:just )?said){End}"
            + $@"|^(?:please )?(?<act>save) (?:(?:that|this|the|your)(?: (?:last|previous))? (?:answer|reply|response)|that|what you (?:just )?said)(?: (?:as|to)(?: a)? (?:note|file))?{End}"
            + $@"|^(?:please )?(?<act>repeat)(?: that| it| what you (?:just )?said)?{End}|^say (?:that|it) (?<act>again){End}|^what did you (?:just )?say{End}"
            + $@"|^(?:please )?(?:say|repeat|translate|read) (?:that|it|the last (?:answer|reply)) (?:in|to|into) (?<to>hindi|english|hinglish|spanish|french|german|japanese){End}"
            + $@"|^(?:isey?|ise|isko|इसे|इसको) (?<act>copy|save|कॉपी|सेव){Do}{End}"
            + $@"|^(?<to>hindi|english|hinglish|हिंदी|इंग्लिश|अंग्रेजी|हिंग्लिश) (?:mein|me|में) (?:bolo|batao|बोलो|बताओ){End}"
            + $@"|^(?:phir se|dobara|फिर से|दोबारा) (?<act>bolo|batao|बोलो|बताओ){End}"),
        ("keys", $@"^(press|hit|tap) (the )?(?<combo>(?:(?:ctrl|control|shift|alt)(?: ?\+ ?| and | ))+(?:[a-z0-9]|enter|tab|delete|home|end|left|right|up|down|plus|minus|f\d)|enter|return|escape|esc|tab|space ?bar|space|backspace|delete|page up|page down|home|end|f[1-9]|(?:left|right|up|down)(?: arrow)?)( key)?{End}"
            + $@"|^(open )?(a )?(?<act>new tab){End}|^(?<act>close) (this |the |that )?(current )?tab{End}|^(go to (the )?|switch to (the )?)?(?<act>next tab|previous tab){End}|^(?<act>reopen) (the |that )?(last |closed |last closed )?tab{End}|^(?<act>go back|go forward|back|select all|copy|paste|zoom in|zoom out|save)( it| this| that| a page| one page| the file| the page)?{End}|^(refresh|reload) (the |this )?(?<act>page|tab){End}|^(go |make it |enter )?(?<act>full ?screen)( mode)?{End}|^(exit|leave) (?<act>full ?screen)( mode)?{End}"),
        ("weather", $@"^(what('?s| is)|how('?s| is)|tell me|show me|check)?( the)? ?weather( like| forecast| report)?( today| now| tomorrow| right now| outside)*( (in|at|for|of) (?<place>.+?))?( today| now| tomorrow| right now)?{End}|^(will|is) it (going to )?(rain|be hot|be cold|raining|hot|cold|sunny)( today| tomorrow| now| outside)*( in (?<place>.+?))?( today| tomorrow)?{End}|^((?<place>[\w ]+?) (ka|ki|mein|me|में|का) )?(aaj |kal |आज |कल )?(ka |का )?(mausam|मौसम)( kaisa| kya| कैसा| क्या)?( hai| rahega| है| रहेगा)?{End}|^((?<place>\p{{L}}[\p{{L}}\p{{M}} ]+?) (में|का) )?(आज |कल )?(मौसम) (कैसा|क्या) (है|रहेगा){End}"),
        ("city", $@"^(my city is|i live in|i'?m in|my home city is|set my city to) (?<place>[\p{{L}}\p{{M}} .'-]{{2,40}}?)( city)?{End}|^(main|mai|मैं) (?<place>[\p{{L}}\p{{M}} ]{{2,30}}?) (mein|me|में) (rehta|rehti|rahta|rahti|रहता|रहती) (hu|hun|hoon|हूँ|हूं){End}"),
        ("power", $@"^(?<op>cancel|stop) (the |that )?(shut ?down|restart|reboot|sleep){End}|^(?<op>shut ?down|turn off|switch off|power off|restart|reboot|sleep|lock|hibernate|log off|log out|sign out)( of)? (the |my |this )?(pc|computer|laptop|system|machine|windows){End}|^(put|send) (the |my )?(pc|computer|laptop) to (?<op>sleep){End}|^(?<op>lock) (the |my )?(screen|it){End}|^(pc|computer|laptop|system|कंप्यूटर|पीसी) (ko )?(?<op>band|shut ?down|restart|lock|sleep|बंद|लॉक|रीस्टार्ट){Do}{End}"),
        ("screenshot", $@"^(take|capture|grab|get)( me)? (a |the )?(screen ?shot|snapshot|picture of (the |my )?screen)( of (this|the screen|my screen))?{End}|^screen ?shot( lo| le lo| please| kheecho)?{End}|^स्क्रीनशॉट (लो|ले लो){End}"),
        ("recycle.empty", $@"^(empty|clear|clean( out| up)?)( out)? (the |my )?(recycle ?bin|trash|dustbin|bin){End}|^(delete|remove) (everything|all( the)?( files| items)?) (in|from) (the |my )?(recycle ?bin|trash|dustbin){End}|^(recycle ?bin|trash|dustbin|रीसायकल बिन|रिशायकल बिन|डस्टबिन) (ko |को )?(khali|saaf|empty|clear|खाली|साफ़|साफ){Do}{End}"),
        ("clipboard", $@"^(?<op>clear|empty|wipe|clean) (my |the )?clipboard{End}|^(?<op>save) (my |the )?clipboard( (as|to)( a)? (note|file|text file)| note)?{End}|^(what('?s| is) (on|in) (my |the )?|(?<op>read|show|check) (my |the )?)clipboard{End}|^clipboard (ko |को )?(?<op>clear|saaf|khali|खाली|साफ़|साफ|save|सेव){Do}{End}|^clipboard (mein|me|में|मे) kya hai{End}|^क्लिपबोर्ड (में|मे) क्या है{End}|^क्लिपबोर्ड (को )?(?<op>खाली|साफ़|साफ|सेव){Do}{End}"),
        ("github.streak", $@"^((go (on|to)|open) (my )?github (and |aur |, )?)?(check |show |tell( me)? |what('?s| is) |get )?(my )?github (contribution |commit )?streak( (right )?now| today| status| count)?{End}|^(how (long|many days) is )?(my )?github (contribution |commit )?streak{End}|^(mera |मेरा )?github (contribution )?streak( kya hai| batao| dikhao| check karo| क्या है| बताओ| दिखाओ)?{End}"),
        ("screen.error", $@"^(?:please )?(?:what(?:'s| is)(?: the| this)?|explain(?: the| this)?|fix(?: the| this)?|read(?: the| this)?|check(?: my screen for)?|debug(?: the| this)?|diagnose(?: the| this)?) (?:error|bug|exception|crash|traceback|warning)s?(?: on (?:my |the |this )?(?:screen|window|terminal|editor|console))?{End}"
            + $@"|^(?:please )?(?:debug|diagnose|check) (?:this |my )?(?:screen|terminal|console) (?:for )?(?:error|bug|exception)s?{End}"
            + $@"|^(?:meri |मेरी )?(?:screen|स्क्रीन) (?:par|pe|पर|पे) (?:kya |क्या )?(?:error|एरर|problem|bug)(?: hai| आ रहा है| है)?(?: batao| explain karo| fix karo| बताओ)?{End}"),
        ("page.summarize", $@"^(?:please )?(?:summari[sz]e|tl;?dr|give me a summary of|brief me on) (?:this|the current|my open|the open) (?:web ?)?(?:page|article|website|site|tab|blog|post){End}"
            + $@"|^(?:ye|yeh|is) (?:page|article|website|tab) (?:ko )?(?:summari[sz]e|short){Do}{End}"
            + $@"|^(?:इस|यह) (?:पेज|आर्टिकल|वेबसाइट) (?:को )?(?:सारांश|समराइज़|समराइज)(?: करो| कर दो)?{End}"),
        ("selection", $@"^(?:please )?(?<act>explain|summari[sz]e|fix|proofread|rewrite|simplify|shorten|define|check|debug|translate)(?: the)?(?: (?:selected|highlighted)(?: text| code| line| paragraph| section)?| this(?: selected| highlighted)?(?: text| code| line| paragraph| section)?| what i (?:selected|highlighted)| selection)(?: (?:for bugs?|errors?|grammar|spelling))?(?: (?:in|to|into) (?<to>hindi|english|hinglish|spanish|french|german|japanese|simple (?:words|english)|bullet points?))?(?: and (?<rep>replace(?: it)?))?{End}"
            + $@"|^(?:please )?find (?:the )?bugs? in (?:this|the selected|my selection|what i selected)(?: code)?{End}"
            + $@"|^(?:please )?make (?:this|the selected(?: text)?|what i selected) (?<act>shorter|simpler|clearer|professional|formal|casual|better){End}"
            + $@"|^what does (?:this|the selected(?: text)?|what i selected) mean{End}"
            + $@"|^(?:isey?|ise|is)(?: selected text| text| code)? (?:ko )?(?:(?<to>hindi|english|hinglish) (?:mein|me) )?(?<act>explain|summari[sz]e|samjhao|samjha|fix|translate|check|simplify)(?: (?:in|to|into|mein|me) (?<to>hindi|english|hinglish))?(?: (?:bug|bugs|error))?{Do}{End}"
            + $@"|^isme (?:kya )?(?<act>bug|error|galat)(?: hai)?(?: dhundo| dhoondo| batao| check karo)?{End}"
            + $@"|^(?:इसे|इसको) (?:(?<to>हिंदी|इंग्लिश|अंग्रेजी|हिंग्लिश) में )?(?<act>समझाओ|समझा दो|अनुवाद करो|ट्रांसलेट करो|ठीक करो|छोटा करो|चेक करो){End}|^इसका मतलब बताओ{End}"),
        ("app.volume", $@"^(?<dir>mute|unmute) (?<app>(?!the\b|my\b|your\b|sound\b|volume\b|audio\b|mic\b|microphone\b|speakers?\b|pc\b|computer\b)[a-z][a-z0-9 .-]{{1,24}}?)(?: (?:app|tab|audio|sound|volume))?{End}"
            + $@"|^(?:set|put|change|lower|raise) (?<app>(?!the\b|my\b|volume\b|sound\b|screen\b|brightness\b)[a-z][a-z0-9 .-]{{1,20}}?)(?:'s)? volume (?:to |at )?(?<set>\d{{1,3}})(?: ?%| percent)?{End}"
            + $@"|^(?:turn|bring|put) (?<app>(?!the\b|my\b|volume\b|sound\b|screen\b|brightness\b|it\b)[a-z][a-z0-9 .-]{{1,20}}?) volume (?<dir>up|down)(?: by (?<by>\d+)(?: ?%)?)?{End}"
            + $@"|^(?<app>(?!awaa?z\b|volume\b|sound\b|mic\b|screen\b)[a-z][a-z0-9 .-]{{1,20}}?) (?:ko )?(?<dir>mute|unmute){Do}{End}"),
        ("sys.toggle", $@"^(?:please )?(?:turn on|enable|switch to|activate|use|set) (?<t>dark mode|light mode|night light|wi-?fi settings|bluetooth settings|display settings|sound settings|battery settings|hotspot settings){End}"
            + $@"|^(?:please )?(?:turn off|disable) (?<off>dark mode|light mode){End}"
            + $@"|^(?:please )?(?:open|show) (?:the |my )?(?<t>wi-?fi|bluetooth|display|sound|battery|power|hotspot|night light)(?: settings)?{End}"
            + $@"|^(?<t>dark mode|light mode|night light)(?: on| karo| kar do| lagao)?{End}|^(?<t>डार्क मोड|लाइट मोड)(?: चालू करो| ऑन करो| लगाओ)?{End}"),
        ("currency", $@"^(?:convert\s+|what(?:'s| is)\s+|how much is\s+)?(?<amt>\d+(?:,\d{{3}})*(?:\.\d+)?)\s*(?<from>usd|inr|eur|gbp|jpy|aud|cad|sgd|aed|cny|chf|krw|rub|dollars?|rupees?|euros?|pounds?|yen|dirhams?|\$|₹|€|£|¥)\s+(?:to|in|into|equals?)\s+(?<to>usd|inr|eur|gbp|jpy|aud|cad|sgd|aed|cny|chf|krw|rub|dollars?|rupees?|euros?|pounds?|yen|dirhams?)(?:\s+today|\s+right now)?{End}"
            + $@"|^(?<amt>\d+(?:\.\d+)?)\s*(?<from>usd|inr|eur|gbp|dollars?|rupees?|euros?|pounds?)\s+(?:kitn[aei]|mein)\s+(?<to>usd|inr|eur|gbp|dollars?|rupees?|euros?|pounds?)(?: hote hain| hota hai| hai)?{End}"),
        ("world.time", $@"^(?:what(?: is|'s)?(?: the)?(?: current)? time|current time|time)(?: is it)? (?:in|at|for) (?<place>[\p{{L}} .'-]{{2,35}}?)(?: right now| now)?{End}|^(?<place>[\p{{L}} ]{{2,25}}?) (?:mein|me|में|मे) (?:abhi )?(?:kya time|kitne baje|time kya|क्या समय|कितने बजे)(?: hai| ho rahe hain| है| हो रहे हैं)?{End}"),
        ("focus.mode", $@"^(?:please )?(?:turn off|exit|stop|end|leave|disable) (?<off>study|exam|reading|padhai|coding|code|dev|developer|work|chill|relax|night|movie|focus|deep focus|deep work|pomodoro) mode{End}"
            + $@"|^(?:please )?(?<off>normal) mode(?: on| karo)?{End}"
            + $@"|^(?:please )?(?:(?:turn on|enable|start|enter|switch to|activate|go to) )?(?:my |the )?(?<mode>study|exam|reading|padhai|coding|code|dev|developer|work|chill|relax|night|movie|focus|deep focus|deep work|pomodoro) mode(?: on| karo| kar do| lagao)?(?: for (?<for>{N} {Unit}))?{End}"
            + $@"|^(?<mode>पढ़ाई|कोडिंग|फोकस|नाइट|चिल) मोड(?: (?:ऑन|चालू|लगाओ|बंद)(?: करो)?)?{End}"),
        ("window", $@"^(?<op>minimi[sz]e|maximi[sz]e|restore) (the |my )?(?<app>.+?)( window| app)?{End}|^(put|move|snap|keep) (the |my )?(?<app>.+?)( window)? (to|on|at) (the )?(?<op>left|right)( side| half)?( of the screen)?{End}|^(?<op>switch to|bring up|focus on|focus)( the| my)? (?!eco|balanced|performance|full power|power saving)(?<app>.+?)( window| app)?{End}|^bring (the |my )?(?<app>.+?) (?<op>to the front|forward){End}|^(?<app>(?!sab\b|saari\b|ye\b|yeh\b|yah\b|video\b|music\b|{Thing}).{{2,30}}?) (ko )?(?<op>band|minimi[sz]e|maximi[sz]e|close|off){Do}{End}|^(?<app>(?!सब |सारी |यह |ये |वीडियो |गाना |{Thing}).{{2,30}}?) (को )?(?<op>बंद|बन्द|ऑफ|ऑफ़|क्लोज़|क्लोज|मिनिमाइज़|मिनिमाइज){Do}{End}"),
        ("agenda", $@"^(show|tell|give)( me)? (today'?s|my|the) (schedule|agenda|tasks?|to-?do( list)?|plan|work)( for today| today)?{End}|^(tell me )?what (work|tasks?|things?) (do )?(i )?(have|do i have|i have|should i|must i)( to)?( (do|finish|complete|get done))?( today| left| left today)?{End}|^what do i have( to (do|finish))?( today| for today)?{End}|^what('?s| is) (on )?(my |today'?s )(schedule|agenda|to-?do( list)?|tasks?)( for today| today)?{End}|^(aaj|आज) (mujhe |मुझे )?(kya kya|kya|kaunsa kaam|क्या क्या|क्या) (karna|kaam|khatam karna|करना|काम)( hai| है| baki hai)?{End}"),
        ("workspace", $@"^open (my |the )?(?<which>previous|last|latest|current) project( again)?{End}|^(pichla|pichhla|पिछला) (?<which>project|प्रोजेक्ट) (kholo|khol do|खोलो|खोल दो){End}"),
    ];

    /// <summary>Broader shapes, checked only after every other command had its chance.</summary>
    public static readonly (string, string)[] Last =
    [
        ("window", $@"^(please )?(?<op>close|quit|exit|kill|hide) (the |my |down )?(?<app>(?!it\b|that\b|this\b|all\b|everything\b).{{2,30}}?)( window| app| application)?{End}|^(please )?(?<op>close|quit|exit) (this|that|the current) (?<app>app|program|application){End}"),
        ("youtube", $@"^(play|chalao) (?<q>(?!a game|the game).{{3,}}?)( for me)?{End}|^(?<q>.{{3,}}?) (?<loose>play karo|chalao|chala do|laga do|चलाओ|चला दो|लगा दो){End}"),
    ];

    /// <summary>"No, …", "Actually, …": a correction of the last request. Only these commands may follow such a word; anything else keeps its usual meaning.</summary>
    public static readonly Regex Fix = new(@"^\s*(no|nope|nahi|nahin|actually|wait|sorry|i mean|not that|नहीं|अरे नहीं)[, .!]+(?=\S)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    public static readonly HashSet<string> Fixable = ["file.open", "file.find", "refer", "youtube", "app.open", "url.open", "search", "volume", "media.pause", "media.skip", "window", "workspace", "scroll", "pick", "weather", "remind"];

    /// <summary>Commands that may be joined with "and" in one sentence. Free text such as a task or a search is left whole.</summary>
    public static readonly HashSet<string> Chainable = ["app.open", "url.open", "window", "volume", "app.volume", "media.pause", "media.skip", "youtube", "file.open", "workspace", "agenda", "next.video", "blocking", "issues", "remaining", "time", "world.time", "weather", "scroll", "pick", "keys", "screenshot", "quiet.on", "quiet.off", "break", "settings.open", "status", "panels", "deals", "payments", "replies", "find.recording", "sync", "remind.list", "profile", "sum", "convert", "currency", "brightness", "sys.toggle", "recycle.empty", "clipboard", "github.streak", "focus.mode"];
    /// <summary>Questions and timers that can't be the tail of a task. "Buy milk and open the parcel" is one task; "buy milk and what's the weather" isn't.</summary>
    static readonly HashSet<string> Apart = ["sum", "weather", "time", "agenda", "volume", "media.pause", "media.skip", "screenshot", "status", "blocking", "next.video", "remind.list"];
    static readonly HashSet<string> Opens = ["task.add", "search", "remember", "correct", "video.new", "type", "remind", "workspace.set", "knowledge", "recall", "delay", "capacity", "file.find", "youtube.favorite"];
    static readonly Regex Sentences = new(@"\s*(?:[.!?।]+\s+|;\s*)(?=\S)|\s*,?\s+(?:and then|then|after that|aur phir|phir|uske baad|और फिर|फिर|उसके बाद)\s+", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly Regex Ands = new(@"\s*,\s*(?:and |aur |और )?|\s+(?:and|aur|और)\s+(?:also )?", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// "Prepare my workspace and open my latest recording" as its separate commands, or null when any part isn't clearly one.
    /// Half of a request is never carried out as if it were the whole.
    /// </summary>
    public static string[]? Split(string text)
    {
        var t = Router.Strip(text).Trim(); if (t.Length is 0 or > 400) return null; var parts = new List<string>();
        foreach (var s in Sentences.Split(t).Select(x => x.Trim(' ', ',', '.')).Where(x => x.Length > 0))
        {
            var pieces = Ands.Split(s).Select(x => x.Trim()).Where(x => x.Length > 0).ToArray(); static bool Timer(Intent i) => i.Name == "remind" && i["timer"] != null;
            // "Remind me to call mom and dad" is one thing; "… and set a timer for ten minutes" plainly starts another.
            if (Router.One(s) is { } whole && (Opens.Contains(whole.Name) && !Timer(whole) && !(pieces.Length == 2 && whole.Name is "remind" or "task.add" && Router.One(pieces[1]) is { } second && (Timer(second) || Apart.Contains(second.Name))) || whole.Name is "youtube" || !Ands.IsMatch(s))) { parts.Add(s); continue; }
            // Only the last piece may be open-ended, because nothing can follow it and be swallowed.
            if (pieces.Length > 1 && pieces.Select((p, n) => Router.One(p) is { } i && (Chainable.Contains(i.Name) || Timer(i) || i.Name is "remind" or "task.add" && (n == pieces.Length - 1 || pieces.Length == 2))).All(x => x)) parts.AddRange(pieces); else parts.Add(s);
        }
        if (parts.Count is < 2 or > 8) return null;
        return parts.All(p => Router.One(p) is { } i && (Chainable.Contains(i.Name) || i.Name is "task.add" or "remind" or "task.done" or "task.start" or "search")) ? [.. parts] : null;
    }
}

/// <summary>Durations as spoken: "in 20 minutes", "1 hour and 30 minutes", "aadhe ghante baad".</summary>
public static partial class Spans
{
    [GeneratedRegex(@"(?<!\w)(?:(?:in|after|for)\s+(?:about\s+)?)?(?<n>\d+(?:\.\d+)?|half an?|half|an?|one|two|three|four|five|six|seven|eight|nine|ten|fifteen|twenty|thirty|forty[- ]five|forty|sixty|ninety|ek|do|teen|char|paanch|panch|das|pandrah|bees|tees|aadhe?|एक|दो|तीन|चार|पाँच|पांच|दस|पंद्रह|बीस|तीस|आधा|आधे)[ -]*(?<u>seconds?|secs?|minutes?|mins?|minat|hours?|hrs?|ghante|ghanta|सेकंड|मिनट|घंटे|घंटा)(?<half> and a half)?(?:\s+(?:baad|mein|me|later|from now|में|बाद))?(?:\s*(?:,|and|aur|और)\s+(?=\d+\s*(?:sec|min|hour)))?", RegexOptions.IgnoreCase)] private static partial Regex Piece();
    static readonly Dictionary<string, double> Words = new() { ["half an"] = .5, ["half a"] = .5, ["half"] = .5, ["a"] = 1, ["an"] = 1, ["one"] = 1, ["two"] = 2, ["three"] = 3, ["four"] = 4, ["five"] = 5, ["six"] = 6, ["seven"] = 7, ["eight"] = 8, ["nine"] = 9, ["ten"] = 10, ["fifteen"] = 15, ["twenty"] = 20, ["thirty"] = 30, ["forty"] = 40, ["forty five"] = 45, ["forty-five"] = 45, ["sixty"] = 60, ["ninety"] = 90, ["ek"] = 1, ["do"] = 2, ["teen"] = 3, ["char"] = 4, ["paanch"] = 5, ["panch"] = 5, ["das"] = 10, ["pandrah"] = 15, ["bees"] = 20, ["tees"] = 30, ["aadha"] = .5, ["aadhe"] = .5, ["aadh"] = .5, ["एक"] = 1, ["दो"] = 2, ["तीन"] = 3, ["चार"] = 4, ["पाँच"] = 5, ["पांच"] = 5, ["दस"] = 10, ["पंद्रह"] = 15, ["बीस"] = 20, ["तीस"] = 30, ["आधा"] = .5, ["आधे"] = .5 };
    public static double? Number(string s) => double.TryParse(s, CultureInfo.InvariantCulture, out var n) ? n : Words.TryGetValue(s.Trim().ToLowerInvariant(), out var v) ? v : null;
    public static double Seconds(string unit) => unit.ToLowerInvariant() is var u && (u.StartsWith('s') || u.StartsWith("से")) ? 1 : u.StartsWith('m') || u.StartsWith('म') ? 60 : 3600;

    /// <returns>The total length and the text without it, or null when no length is named.</returns>
    public static (TimeSpan Span, string Left)? Find(string text)
    {
        double s = 0; var found = false; var rest = Piece().Replace(text.Normalize(), m => { if (Number(m.Groups["n"].Value) is not { } n) return m.Value; found = true; s += (n + (m.Groups["half"].Success ? .5 : 0)) * Seconds(m.Groups["u"].Value); return " "; });
        return found && s > 0 ? (TimeSpan.FromSeconds(s), Regex.Replace(rest, @"\s{2,}", " ").Trim(' ', ',', '.')) : null;
    }
}

/// <summary>Plain arithmetic, worked out exactly instead of guessed by a model.</summary>
public static partial class Sums
{
    [GeneratedRegex(@"^(what('?s| is)|calculate|compute|how much is|work out|solve)\s+", RegexOptions.IgnoreCase)] private static partial Regex Asked();
    [GeneratedRegex(@"\s*(=|kitna (hota|hua|hoga)( hai)?|कितना (होता|हुआ|होगा)( है)?|equals( what)?)?\s*[?.!]*$", RegexOptions.IgnoreCase)] private static partial Regex Tail();
    [GeneratedRegex(@"(?<a>\d+(?:\.\d+)?)\s*(?:%|percent|per cent)\s*(?:of|off?)\s*(?<b>\d+(?:\.\d+)?)", RegexOptions.IgnoreCase)] private static partial Regex Of();
    [GeneratedRegex(@"(?<b>\d+(?:\.\d+)?)\s*(?:ka|का)\s*(?<a>\d+(?:\.\d+)?)\s*(?:%|percent|प्रतिशत|परसेंट)", RegexOptions.IgnoreCase)] private static partial Regex Ka();

    /// <returns>The sum as understood and its value, or null if the sentence isn't purely a sum.</returns>
    public static (string Shown, double Value)? Read(string text)
    {
        var t = Asked().Replace(text.Trim(), ""); var asked = t.Length != text.Trim().Length; var cut = Tail().Match(t); if (cut.Success && cut.Value.Trim().Length > 0 && cut.Value.Any(char.IsLetter) || cut.Value.Contains('=')) asked = true; t = Tail().Replace(t, "", 1); t = Regex.Replace(t, @"(?<=\d),(?=\d{2,3}(\D|$))", "");
        var off = Regex.IsMatch(t, @"percent off|% off", RegexOptions.IgnoreCase); if (off) return null;
        t = Of().Replace(t, "(${a}/100*${b})"); t = Ka().Replace(t, "(${a}/100*${b})"); var words = false;
        foreach (var (w, s) in new[] { (@"\bmultiplied by\b|\btimes\b|\binto\b|\bguna\b|×|(?<=\d)\s*x\s*(?=\d)", "*"), (@"\bdivided by\b|\bover\b|÷", "/"), (@"\bplus\b|\bjama\b", "+"), (@"\bminus\b|−|–", "-"), (@"\bto the power( of)?\b|\*\*", "^"), (@"\bsquared\b", "^2"), (@"\bcubed\b", "^3"), (@"\bsquare root of\b", "√") }) { var n = Regex.Replace(t, w, s, RegexOptions.IgnoreCase); words |= n != t; t = n; }
        t = t.Trim(); if (t.Length is 0 or > 120 || !Regex.IsMatch(t, @"^[\d\s.+\-*/()^√]+$") || !t.Any(char.IsDigit)) return null;
        if (Regex.Count(t, @"\d+(\.\d+)?") < 2 && !t.Contains('√')) return null; if (!asked && !words && !t.Contains('%') && !Regex.IsMatch(t, @"[+*^]|\s[-/]\s")) return null; // a bare 12/25 or 2026-12-18 is a date
        try { var p = new Parser(t); var v = p.All(); return double.IsFinite(v) ? (Regex.Replace(t, @"\s*([+*/]|(?<=\d\s*)-)\s*", " $1 ").Replace("*", "×").Replace("/", "÷").Trim(), Math.Round(v, 10)) : null; } catch (FormatException) { return null; }
    }
    public static string Say(double v) => v.ToString(Math.Abs(v) is > 0 and < .01 ? "0.######" : "#,##0.####", CultureInfo.InvariantCulture);

    sealed class Parser(string s)
    {
        int i; char C { get { while (i < s.Length && s[i] == ' ') i++; return i < s.Length ? s[i] : '\0'; } }
        public double All() { var v = Add(); return C == '\0' ? v : throw new FormatException(); }
        double Add() { var v = Mul(); while (C is '+' or '-') { var o = s[i++]; var r = Mul(); v = o == '+' ? v + r : v - r; } return v; }
        double Mul() { var v = Sign(); while (C is '*' or '/') { var o = s[i++]; var r = Sign(); v = o == '*' ? v * r : v / r; } return v; }
        double Sign() { if (C == '-') { i++; return -Sign(); } if (C == '+') { i++; return Sign(); } return Pow(); }
        double Pow() { var v = Atom(); if (C == '^') { i++; v = Math.Pow(v, Sign()); } return v; }
        double Atom()
        {
            if (C == '√') { i++; return Math.Sqrt(Atom()); }
            if (C == '(') { i++; var v = Add(); if (C != ')') throw new FormatException(); i++; return v; }
            var a = i; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++; return double.TryParse(s.AsSpan(a, i - a), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) ? n : throw new FormatException();
        }
    }
}

/// <summary>Instant offline unit conversions (length, weight, temperature, data, speed, volume, time).</summary>
public static partial class Units
{
    [GeneratedRegex(@"^(?:convert\s+|what(?:'s| is)\s+|how (?:many|much) (?<to0>[a-z°/\s]+?) (?:is|are|in)\s+)?(?<v>-?\d+(?:\.\d+)?)\s*(?<from>°?\s*[a-z/]+)\s+(?:to|in|into|as|kitn[aei]\s+(?:is\s+)?)\s*(?<to1>°?\s*[a-z/]+)(?:\s+hota hai|\s+hote hain|\s+hai)?[?.!।]*$", RegexOptions.IgnoreCase)]
    private static partial Regex Pattern();

    // (canonical, group, factor-to-base, display)
    static readonly Dictionary<string, (string Group, double Factor, string Label)> Map = new(StringComparer.OrdinalIgnoreCase)
    {
        ["mm"] = ("len", 0.001, "mm"), ["millimeter"] = ("len", 0.001, "mm"), ["millimeters"] = ("len", 0.001, "mm"),
        ["cm"] = ("len", 0.01, "cm"), ["centimeter"] = ("len", 0.01, "cm"), ["centimeters"] = ("len", 0.01, "cm"),
        ["m"] = ("len", 1, "m"), ["meter"] = ("len", 1, "m"), ["meters"] = ("len", 1, "m"), ["metre"] = ("len", 1, "m"), ["metres"] = ("len", 1, "m"),
        ["km"] = ("len", 1000, "km"), ["kilometer"] = ("len", 1000, "km"), ["kilometers"] = ("len", 1000, "km"), ["kilometre"] = ("len", 1000, "km"), ["kilometres"] = ("len", 1000, "km"),
        ["in"] = ("len", 0.0254, "in"), ["inch"] = ("len", 0.0254, "inches"), ["inches"] = ("len", 0.0254, "inches"),
        ["ft"] = ("len", 0.3048, "ft"), ["foot"] = ("len", 0.3048, "ft"), ["feet"] = ("len", 0.3048, "ft"),
        ["yd"] = ("len", 0.9144, "yd"), ["yard"] = ("len", 0.9144, "yards"), ["yards"] = ("len", 0.9144, "yards"),
        ["mi"] = ("len", 1609.344, "miles"), ["mile"] = ("len", 1609.344, "miles"), ["miles"] = ("len", 1609.344, "miles"),

        ["mg"] = ("wt", 0.001, "mg"), ["milligram"] = ("wt", 0.001, "mg"), ["milligrams"] = ("wt", 0.001, "mg"),
        ["g"] = ("wt", 1, "g"), ["gm"] = ("wt", 1, "g"), ["gram"] = ("wt", 1, "g"), ["grams"] = ("wt", 1, "g"),
        ["kg"] = ("wt", 1000, "kg"), ["kilogram"] = ("wt", 1000, "kg"), ["kilograms"] = ("wt", 1000, "kg"), ["kilo"] = ("wt", 1000, "kg"),
        ["oz"] = ("wt", 28.349523125, "oz"), ["ounce"] = ("wt", 28.349523125, "oz"), ["ounces"] = ("wt", 28.349523125, "oz"),
        ["lb"] = ("wt", 453.59237, "lbs"), ["lbs"] = ("wt", 453.59237, "lbs"), ["pound"] = ("wt", 453.59237, "lbs"), ["pounds"] = ("wt", 453.59237, "lbs"),

        ["c"] = ("temp", 1, "°C"), ["°c"] = ("temp", 1, "°C"), ["celsius"] = ("temp", 1, "°C"),
        ["f"] = ("temp", 1, "°F"), ["°f"] = ("temp", 1, "°F"), ["fahrenheit"] = ("temp", 1, "°F"),
        ["k"] = ("temp", 1, "K"), ["kelvin"] = ("temp", 1, "K"),

        ["b"] = ("data", 1, "bytes"), ["byte"] = ("data", 1, "bytes"), ["bytes"] = ("data", 1, "bytes"),
        ["kb"] = ("data", 1024, "KB"), ["mb"] = ("data", 1048576, "MB"), ["gb"] = ("data", 1073741824, "GB"), ["tb"] = ("data", 1099511627776, "TB"),

        ["kmh"] = ("spd", 1 / 3.6, "km/h"), ["km/h"] = ("spd", 1 / 3.6, "km/h"), ["kph"] = ("spd", 1 / 3.6, "km/h"),
        ["mph"] = ("spd", 0.44704, "mph"), ["m/s"] = ("spd", 1, "m/s"), ["mps"] = ("spd", 1, "m/s"),

        ["ml"] = ("vol", 0.001, "mL"), ["l"] = ("vol", 1, "L"), ["liter"] = ("vol", 1, "L"), ["liters"] = ("vol", 1, "L"), ["litre"] = ("vol", 1, "L"), ["litres"] = ("vol", 1, "L"),
        ["cup"] = ("vol", 0.2365882365, "cups"), ["cups"] = ("vol", 0.2365882365, "cups"),
        ["gal"] = ("vol", 3.785411784, "gallons"), ["gallon"] = ("vol", 3.785411784, "gallons"), ["gallons"] = ("vol", 3.785411784, "gallons"),

        ["s"] = ("time", 1, "seconds"), ["sec"] = ("time", 1, "seconds"), ["secs"] = ("time", 1, "seconds"), ["second"] = ("time", 1, "seconds"), ["seconds"] = ("time", 1, "seconds"),
        ["min"] = ("time", 60, "minutes"), ["mins"] = ("time", 60, "minutes"), ["minute"] = ("time", 60, "minutes"), ["minutes"] = ("time", 60, "minutes"),
        ["h"] = ("time", 3600, "hours"), ["hr"] = ("time", 3600, "hours"), ["hrs"] = ("time", 3600, "hours"), ["hour"] = ("time", 3600, "hours"), ["hours"] = ("time", 3600, "hours"),
        ["day"] = ("time", 86400, "days"), ["days"] = ("time", 86400, "days"),
        ["wk"] = ("time", 604800, "weeks"), ["week"] = ("time", 604800, "weeks"), ["weeks"] = ("time", 604800, "weeks"),
    };

    public static (string From, string To, string Result)? Read(string text)
    {
        var t = text.Trim();
        var m = Pattern().Match(t);
        if (!m.Success) return null;
        var fromRaw = m.Groups["from"].Value.Trim().ToLowerInvariant();
        var toRaw = (m.Groups["to1"].Success && m.Groups["to1"].Value.Length > 0 ? m.Groups["to1"].Value : m.Groups["to0"].Value).Trim().ToLowerInvariant();
        if (!Map.TryGetValue(fromRaw, out var f) || !Map.TryGetValue(toRaw, out var to) || f.Group != to.Group || f.Label == to.Label) return null;
        if (!double.TryParse(m.Groups["v"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) return null;

        double res;
        if (f.Group == "temp")
        {
            var c = f.Label switch { "°C" => v, "°F" => (v - 32) * 5 / 9, _ => v - 273.15 };
            res = to.Label switch { "°C" => c, "°F" => c * 9 / 5 + 32, _ => c + 273.15 };
        }
        else res = v * f.Factor / to.Factor;

        if (!double.IsFinite(res)) return null;
        var vStr = v.ToString("#,##0.####", CultureInfo.InvariantCulture);
        var rStr = res.ToString(Math.Abs(res) is > 0 and < 0.01 ? "0.######" : "#,##0.##", CultureInfo.InvariantCulture);
        return ($"{vStr} {f.Label}", to.Label, $"{vStr} {f.Label} = {rStr} {to.Label}");
    }
}

/// <summary>Instant offline world clock lookup using Windows TimeZoneInfo.</summary>
public static class WorldTime
{
    static readonly Dictionary<string, (string TzId, string Name)> Cities = new(StringComparer.OrdinalIgnoreCase)
    {
        ["india"] = ("India Standard Time", "India"), ["ist"] = ("India Standard Time", "India"), ["delhi"] = ("India Standard Time", "Delhi"), ["new delhi"] = ("India Standard Time", "New Delhi"),
        ["mumbai"] = ("India Standard Time", "Mumbai"), ["bangalore"] = ("India Standard Time", "Bengaluru"), ["bengaluru"] = ("India Standard Time", "Bengaluru"), ["pune"] = ("India Standard Time", "Pune"),
        ["kolkata"] = ("India Standard Time", "Kolkata"), ["chennai"] = ("India Standard Time", "Chennai"), ["hyderabad"] = ("India Standard Time", "Hyderabad"),
        ["london"] = ("GMT Standard Time", "London"), ["uk"] = ("GMT Standard Time", "London"), ["england"] = ("GMT Standard Time", "London"), ["gmt"] = ("UTC", "GMT/UTC"), ["utc"] = ("UTC", "UTC"),
        ["new york"] = ("Eastern Standard Time", "New York"), ["nyc"] = ("Eastern Standard Time", "New York"), ["boston"] = ("Eastern Standard Time", "Boston"), ["miami"] = ("Eastern Standard Time", "Miami"), ["toronto"] = ("Eastern Standard Time", "Toronto"), ["est"] = ("Eastern Standard Time", "Eastern Time"), ["eastern"] = ("Eastern Standard Time", "Eastern Time"),
        ["chicago"] = ("Central Standard Time", "Chicago"), ["dallas"] = ("Central Standard Time", "Dallas"), ["cst"] = ("Central Standard Time", "Central Time"),
        ["denver"] = ("Mountain Standard Time", "Denver"), ["mst"] = ("Mountain Standard Time", "Mountain Time"),
        ["los angeles"] = ("Pacific Standard Time", "Los Angeles"), ["la"] = ("Pacific Standard Time", "Los Angeles"), ["san francisco"] = ("Pacific Standard Time", "San Francisco"), ["sf"] = ("Pacific Standard Time", "San Francisco"), ["seattle"] = ("Pacific Standard Time", "Seattle"), ["vancouver"] = ("Pacific Standard Time", "Vancouver"), ["pst"] = ("Pacific Standard Time", "Pacific Time"), ["pacific"] = ("Pacific Standard Time", "Pacific Time"),
        ["paris"] = ("Romance Standard Time", "Paris"), ["france"] = ("Romance Standard Time", "Paris"), ["madrid"] = ("Romance Standard Time", "Madrid"), ["spain"] = ("Romance Standard Time", "Madrid"),
        ["berlin"] = ("W. Europe Standard Time", "Berlin"), ["germany"] = ("W. Europe Standard Time", "Berlin"), ["rome"] = ("W. Europe Standard Time", "Rome"), ["italy"] = ("W. Europe Standard Time", "Rome"), ["amsterdam"] = ("W. Europe Standard Time", "Amsterdam"), ["zurich"] = ("W. Europe Standard Time", "Zurich"),
        ["dubai"] = ("Arabian Standard Time", "Dubai"), ["uae"] = ("Arabian Standard Time", "Dubai"), ["abu dhabi"] = ("Arabian Standard Time", "Abu Dhabi"),
        ["riyadh"] = ("Arab Standard Time", "Riyadh"), ["doha"] = ("Arab Standard Time", "Doha"), ["istanbul"] = ("Turkey Standard Time", "Istanbul"), ["turkey"] = ("Turkey Standard Time", "Istanbul"),
        ["tokyo"] = ("Tokyo Standard Time", "Tokyo"), ["japan"] = ("Tokyo Standard Time", "Tokyo"), ["seoul"] = ("Korea Standard Time", "Seoul"), ["korea"] = ("Korea Standard Time", "Seoul"),
        ["singapore"] = ("Singapore Standard Time", "Singapore"), ["hong kong"] = ("China Standard Time", "Hong Kong"), ["beijing"] = ("China Standard Time", "Beijing"), ["shanghai"] = ("China Standard Time", "Shanghai"), ["china"] = ("China Standard Time", "China"),
        ["bangkok"] = ("SE Asia Standard Time", "Bangkok"), ["thailand"] = ("SE Asia Standard Time", "Bangkok"),
        ["sydney"] = ("AUS Eastern Standard Time", "Sydney"), ["melbourne"] = ("AUS Eastern Standard Time", "Melbourne"), ["australia"] = ("AUS Eastern Standard Time", "Sydney"),
        ["auckland"] = ("New Zealand Standard Time", "Auckland"), ["new zealand"] = ("New Zealand Standard Time", "Auckland"),
        ["kathmandu"] = ("Nepal Standard Time", "Kathmandu"), ["nepal"] = ("Nepal Standard Time", "Nepal"),
        ["dhaka"] = ("Bangladesh Standard Time", "Dhaka"), ["bangladesh"] = ("Bangladesh Standard Time", "Bangladesh"),
        ["colombo"] = ("Sri Lanka Standard Time", "Colombo"), ["sri lanka"] = ("Sri Lanka Standard Time", "Sri Lanka"),
        ["karachi"] = ("Pakistan Standard Time", "Karachi"), ["pakistan"] = ("Pakistan Standard Time", "Pakistan"),
        ["लंदन"] = ("GMT Standard Time", "London"), ["टोक्यो"] = ("Tokyo Standard Time", "Tokyo"), ["दुबई"] = ("Arabian Standard Time", "Dubai"), ["न्यूयॉर्क"] = ("Eastern Standard Time", "New York"),
    };

    public static (string City, DateTimeOffset Local, string Diff)? Lookup(string place, DateTimeOffset now)
    {
        var key = place.Trim().TrimEnd('?', '.', '!', '।');
        if (!Cities.TryGetValue(key, out var hit)) return null;
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(hit.TzId);
            var there = TimeZoneInfo.ConvertTime(now, tz);
            var delta = there.Offset - now.Offset;
            string diff;
            if (Math.Abs(delta.TotalMinutes) < 1) diff = "same time as you";
            else
            {
                var abs = delta.Duration();
                var hrs = (int)abs.TotalHours; var mins = abs.Minutes;
                var span = hrs > 0 && mins > 0 ? $"{hrs}h {mins}m" : hrs > 0 ? $"{hrs} {(hrs == 1 ? "hour" : "hours")}" : $"{mins} min";
                diff = delta > TimeSpan.Zero ? $"{span} ahead of you" : $"{span} behind you";
            }
            return (hit.Name, there, diff);
        }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException) { return null; }
    }
}
