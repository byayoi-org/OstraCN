[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$GamePath)
$ErrorActionPreference = 'Stop'
$base = Split-Path -Parent $PSScriptRoot
$game = (Resolve-Path -LiteralPath $GamePath).Path
$build = Join-Path $base 'build'
$stage = Join-Path $build ('stage-' + [guid]::NewGuid().ToString('N'))
$version=(Get-Content -LiteralPath "$base\version.txt" -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') {throw 'Invalid release version'}
$package = Join-Path $stage "OstraCN-$version"
$payload = Join-Path $package 'payload'
$loader = Join-Path $stage 'loader'
$gameHashes = [ordered]@{
  'Ostranauts_Data/level1' = '7E0C2EA7F36D20362E2ECF6DDDBC012581A1D3D66702218C64EE06049F08702A'
  'Ostranauts_Data/level2' = 'EA20E10E17EDDA7420245C0F71300266E29A9BFB6C8735577F7FC619176F4598'
  'Ostranauts_Data/sharedassets0.assets' = 'CFAADB68532B788C25CD041FC5541A322DF757D8C8689CCCC7182EDA85C1F0C5'
  'Ostranauts_Data/StreamingAssets/data/tsv/output/stakes/contexts/contexts_STKMedHeistDissuade.json' = 'EAD061DE31364AA044CD83B559DADD9A83340A042DA187B0AF026C3229C5E24A'
  'Ostranauts_Data/StreamingAssets/data/tsv/output/stakes/contexts/contexts_STKMedHeistPersuade.json' = 'B25B0F01FAFCC9CFE8D35928DBF6EF2A402CD148A8141BF3071114AF6288153C'
  'Ostranauts_Data/StreamingAssets/data/tsv/output/stakes/interactions/interactions_STKMedHeistDissuade.json' = '20B49CBBE1EC277FDE55DB445A49B71B269C9AB39CAEF2C0F1A4273C424C8FFB'
  'Ostranauts_Data/StreamingAssets/data/tsv/output/stakes/interactions/interactions_STKMedHeistPersuade.json' = 'A594F75B85FDFEBC6245F8A2842B62DA229D2A37D1D9516547D26018CAB880F2'
  'Ostranauts_Data/StreamingAssets/data/tsv/output/stakes/interactions/interactions_STKShipSurrender_AIDemand.json' = '891671491E7CA14250EF9272A6FA1D6960884EB280CB7C3EDD6F85FC48421190'
  'Ostranauts_Data/StreamingAssets/data/tsv/output/stakes/interactions/interactions_STKShipSurrender_AIOffer.json' = 'B4C356610AC2044AD13F2D11C9FC759D6A709A01785DA22724651A7846995C43'
  'Ostranauts_Data/StreamingAssets/data/tsv/output/stakes/interactions/interactions_STKShipSurrender_PlayerDemand.json' = '1E77E0419CE5309F7B194B4F863BFA0030FAA3E3121D788541C54195F4013394'
  'Ostranauts_Data/StreamingAssets/data/tsv/output/stakes/interactions/interactions_STKShipSurrender_PlayerOffer.json' = '449756666525BAC6071606EF5E6C954CE6EB6B39F483BEB65D2C306F50E13F64'
  'Ostranauts_Data/StreamingAssets/data/tsv/output/stakes/interactions/interactions_STKStrangerMeet.json' = '61F23C31571F5EE820993D4A4B75F015135B94C1C0CBA5971C8573DD59DEDA59'
  'Ostranauts_Data/level0' = 'BC9E50A75442B5A46E53C02BF5CD5A3A2E136920696C0AE41A36599CA6CE4518'
  'Ostranauts_Data/resources.assets' = '8B33F693383834A223D3FBFE298ADDF2B30E52DE5B358D76C773A50254226A40'
  'Ostranauts_Data/StreamingAssets/data/market/Production/production_maps.json' = 'DF57B9FEC765D3480872A8202A2069259049F5C50A781687EE95EDDF22FA6364'
  'Ostranauts_Data/Managed/UnityEngine.UI.dll' = '83812C0F886502F33ABACC8267BDD42B91680122E9093EDD92FF970535D9DCE0'
  'Ostranauts_Data/StreamingAssets/data/ads/ads.json' = '0D2C8A87B57D4FAF235E76BDB5A8A304C31F3BD4E3AD1E1F4AF0FC94B5FDE01E'
  'Ostranauts_Data/StreamingAssets/data/headlines/headlines.json' = '136B661DFC2193621835F6673FD54942E84C2C7463FAA589CE46369F41C82861'
  'Ostranauts_Data/StreamingAssets/data/guipropmaps/guipropmaps.json' = 'B2FB6E468560D56D04C9C942A97E140381AA1EAA14AB208B15BF94283EAA6E34'
  'Ostranauts_Data/StreamingAssets/data/racing/leagues/leagues.json' = '3E440EF2B16A9199428D6157315C8D36A60F3767AA82E0ED17060B8909B7318A'
  'Ostranauts_Data/StreamingAssets/data/racing/tracks/racetracks.json' = 'B807AA9541EBB214A0ABA56FF3B27857ECBA78AFC6AE8E5197956D21ADA9B6BB'
  'Ostranauts_Data/StreamingAssets/data/cooverlays/cooverlays.json' = 'DD62B1E108DE3D83D6CDDE61C3D59C1BF5F081FB1F8989ED04E1DB557B822DF0'
  'Ostranauts_Data/StreamingAssets/data/cooverlays/cooverlays_clothes.json' = '2EE54E3F0FEA1FAAACF598FFA85C4165DDE6AF75BF76B02CEC04433AC7CA3B6E'
  'Ostranauts_Data/StreamingAssets/data/cooverlays/cooverlays_containers.json' = 'F37B8A8905E88B9A366B44E33BC2C810F421DD5817435C40B33426B35379A722'
  'Ostranauts_Data/StreamingAssets/data/cooverlays/cooverlays_datafiles.json' = '38700DD2D46ECAACD928B381CFF8C74AE5D8227AAF9FB0C55F5D21C95EC27FA6'
  'Ostranauts_Data/StreamingAssets/data/cooverlays/cooverlays_decor.json' = '36C138C3C1416F745303ACBB52E50BB9410708517092FB7467386072C0851E0F'
  'Ostranauts_Data/StreamingAssets/data/cooverlays/cooverlays_floors.json' = '0D611514F976962B3C1C65AD7D3EA1517EC8F4F13D886D42C551CCF46F62C1DF'
  'Ostranauts_Data/StreamingAssets/data/cooverlays/cooverlays_legacy.json' = '3EA7C1BF38E0536C5DF4E1A5B7271F7EC042A87881290D1B842B30CDE491A90E'
  'Ostranauts_Data/StreamingAssets/data/cooverlays/cooverlays_navmods.json' = '045298C3EF48A9F30980BF8ECE7E1CAF7EFD7B34A0C71782D4FF6B04101E3D5F'
  'Ostranauts_Data/StreamingAssets/data/cooverlays/cooverlays_plots.json' = 'E26E6A9C4BAA8B2C33A252083D15FD295D2A7D6D43A79F816C7F25C5A1B68693'
  'Ostranauts_Data/StreamingAssets/data/cooverlays/cooverlays_traders.json' = 'F13A48AA97D5619E868F3F876798B5EC9441E48B13CEE11CFABDF01586BFF32E'
  'Ostranauts_Data/StreamingAssets/data/ledgerdefs/ledgerdefs.json' = '72C7987353C9E95354EAB928F7A6138B1E51637B03C75E6AB016C3C5B4483C97'
  'Ostranauts_Data/StreamingAssets/data/rooms/rooms.json' = '69190E4D8B622B2DED567B8BEACD09B2FBFD9B21438BC05A90A78F3FCA1281AE'
  'Ostranauts_Data/StreamingAssets/data/slots/slots.json' = '45958106D61F5FAAF287C78D20B92E45727C288570FBFB4FE880100AB8B0ADEC'
  'Ostranauts_Data/StreamingAssets/data/slots/slots_wounds.json' = '6E0AB10EF095BD794BB6A044FC327D4697A79714A2B9955BDECC3B412A6C7E57'
  'Ostranauts_Data/StreamingAssets/data/market/CoCollections/cocollections.json' = '56C2DB9B21F5F69E99FA8E6FEBB260839AB31309B562D91FBC8912CFBB1BE1F9'
  'Ostranauts_Data/StreamingAssets/data/jobitems/jobitems.json' = '7F39B631B8094A6DEE9D46ADC5018B7E00695168FAF919F8FD4EF59A96DD26B4'
  'Ostranauts_Data/StreamingAssets/data/homeworlds/homeworlds.json' = 'EA55E6A7B38DA6E5AC43D938D8F6DFFD70DE5895C19EC6D67086DB5E930B67DF'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_hacking.json' = '6BA45279B69F9BDE6923B53EC0AF43BA2ED35F2EF794341FE23309DA9CDEEA21'
  'Ostranauts_Data/StreamingAssets/data/conditions/conditions_pda.json' = 'F27A0116A35A900CA0248E19D9DDECB783AB20C8AA3069DF3C03B6FC48BECA9D'
  'Ostranauts_Data/StreamingAssets/data/conditions/conditions_plots.json' = '8A55219AAF4B175CBE7F3FEBFC6929F2A9CBAD97B9249656EDC66EC40B8864EC'
  'Ostranauts_Data/StreamingAssets/data/conditions/conditions_crime_BCER.json' = '0204E416EDD32A22EE9D10A678C81156A4396534945E986A7628495658F93A9E'
  'Ostranauts_Data/StreamingAssets/data/conditions/conditions_crime_EJDR.json' = 'E374413F65E8685DF3664ABA9EEE1E162C8C94A13D62286DC9E40B731153F7DB'
  'Ostranauts_Data/StreamingAssets/data/conditions/conditions_crime_HQCH.json' = 'D5C3D6FE415021FAC5EE8F32B7146B02BE1A5CAFE0B77729C8F8B33464AFE462'
  'Ostranauts_Data/StreamingAssets/data/conditions/conditions_crime_JATL.json' = 'BFDD51258856A46EAC88C68AA18632814B6936C3492BC3C14BF10EC6E5AE0ED0'
  'Ostranauts_Data/StreamingAssets/data/conditions/conditions_crime_JFTS.json' = '88D688826487C897DFC20737C73797FBCFC57C0F1EC6759A16F921CAC0111AE2'
  'Ostranauts_Data/StreamingAssets/data/conditions/conditions_crime_MHNG.json' = '4A72740F0493598B41E93719388263EB00D83FF3E86D855B47764B5C8C6831D9'
  'Ostranauts_Data/StreamingAssets/data/conditions/conditions_crime_MSUZ.json' = 'CA8E9058ACD38BED70ECA4F6D7345E510A27E4A4524EE452FDF6802E85660F5D'
  'Ostranauts_Data/StreamingAssets/data/conditions/conditions_crime_MTRS.json' = '63BF8E4EC38BBB87B4181E622AF78EAD190DCE66795B3B92FC87A19D76FB6AE6'
  'Ostranauts_Data/StreamingAssets/data/conditions/conditions_crime_MVOL.json' = '4E3A5621BFDE04862A30B323F7610B151185D6C7F025888E0FB5A908A77E04B4'
  'Ostranauts_Data/StreamingAssets/data/conditions/conditions_crime_SVIR.json' = 'A7853C4DA9BD4E627CB297271CBDDAAC8D20EE12C6DE6406081803F453D88CF7'
  'Ostranauts_Data/StreamingAssets/data/installables/installables.json' = 'B207EC8A48AF70E9F36B151E37F0722491349BBF9A7157C52BECC51CA8A12AE8'
  'Ostranauts_Data/StreamingAssets/data/installables/installables_dismantle.json' = 'C5EA021CB59C45724C758266E1AD9AC0F2190ECE231DA97D9A3C73CA70552EDC'
  'Ostranauts_Data/StreamingAssets/data/installables/installables_legacy.json' = '9AE5647C619E4E593EB5C1BB49035DE7F5928B4C951BAA17A3B0A69561C0993A'
  'Ostranauts_Data/StreamingAssets/data/installables/installables_repair.json' = '205057AE776BBD5946DE9F9C2B436C4289A18ADA0A29312B3507FA2A83436A7B'
  'Ostranauts_Data/StreamingAssets/data/installables/installables_undamage.json' = 'CA2FB1F7AC4C03A6CDF72E1E8E8C1D60636E342F682C284113981F30BFE2CB6A'
  'Ostranauts_Data/StreamingAssets/data/conditions_simple/conditions_simple.json' = 'C14F8B57547D62100B5CC494FB30BB3215FC3BA51859E56EEC35D25C09CD4193'
  'Ostranauts_Data/StreamingAssets/data/context/context.json' = '834DED39523987C976CD421DE7C13F7B84CDAA3825BBE1BC5B343D5C348FD82E'
  'Ostranauts_Data/StreamingAssets/data/interactions/plotIAs/interactions_plots_ceres_bc.json' = '73930D34342F9166E5EEB58389826C0AC66F9D51065AEACA4E77B6B4FA1D3634'
  'Ostranauts_Data/StreamingAssets/data/interactions/plotIAs/interactions_plots_ceres_p5.json' = 'C533438ECA047B884145D25779D7207885EFD5421998659C424E28CC7823F96A'
  'Ostranauts_Data/StreamingAssets/data/interactions/plotIAs/interactions_plots_ceres_p4.json' = 'E54183091B9634E3D91334B04898A4BF039F75C90751585BA0E4922CA32CD6E9'
  'Ostranauts_Data/StreamingAssets/data/interactions/plotIAs/interactions_plots.json' = '61CAD1A091924F9F95C75DED7A8DEC1BA23B13AD965653DC85F093EDCFA65A91'
  'Ostranauts_Data/StreamingAssets/data/interactions/plotIAs/interactions_plots_whodunnit.json' = 'B389D2CA2D4754E41F0F5858C2EFAE3F0392F84DCACA31A54823F0346F36BC80'
  'Ostranauts_Data/StreamingAssets/data/interactions/plotIAs/interactions_plots_79au.json' = 'D2732FAB3ACD424D6EF9A1F136B6ED72D01E4D72BC54DAA2D573D6FE7F0CF498'
  'Ostranauts_Data/StreamingAssets/data/interactions/plotIAs/interactions_plots_meat.json' = '9B8367F2EB92962A09C77A71E76002C469E6BE8595A254E1677CC165AE98B7BF'
  'Ostranauts_Data/StreamingAssets/data/interactions/plotIAs/interactions_plots_merga.json' = '98DB32469A02EAFCD7953AAF2773FBCC2A8C7047BE36FFEDFA67D53D3C4F490E'
  'Ostranauts_Data/StreamingAssets/data/interactions/plotIAs/interactions_plots_ceres_p1.json' = '660A584B2546FE91A0E5FB13A23AFC5CAFDD70C1864F27CEA25315A8B7153F3F'
  'Ostranauts_Data/StreamingAssets/data/interactions/plotIAs/interactions_plots_ceres_p2.json' = '0A157B6A8FBA66FA9D68669CAE3F2FC6CB1CB77897D816138EE1BC9037AD96F0'
  'Ostranauts_Data/StreamingAssets/data/interactions/plotIAs/interactions_plots_ceres_p3.json' = '0CDACF2FC2324942E4FE3797FF6FF64266F955FC93ECDD1277EC54950BCB7044'
  'Ostranauts_Data/StreamingAssets/data/interactions/plotIAs/interactions_plots_ceres_triggers.json' = '4B186528110A8EBC264EC2132E9B92420F80DA0122CFDD97B4AC6D9AD11518E9'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_datafiles.json' = 'B0C158801CCF732C5C15A99052BCF89D98B0ED850FD794DAE8D8049F24637F09'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_stk_template.json' = 'DBACE20B993965B9FA908F2FC84393D0FEA82A100654E2F8FCD7FB54521332EC'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_pledges.json' = '56CFC9C95415CB12B83F9266FDC1A07723A0D1179C6DE6BA86F2D6954FC6A825'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_crime_BCER.json' = '9A1F77D3988396691AF9D6CE4BDD515E6355C54294288F393384EC09208A88D0'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_crime_EJDR.json' = 'E55B776F91C894537BB6793C6EDCBA9577DC2AFC4F2F24E6FEFB22E2BA4D4533'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_crime_HQCH.json' = '2288690D9E727864ED03A39024556A82A5EB68B62D453E5FC7670BD85F62309A'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_crime_JATL.json' = '6914FCD47F8B50CAA8F8D8D543E8AD548E0FBC382109A7756A78352AD59F9F94'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_crime_JFTS.json' = '2EAE6EF15FAFA4DB42E75E4276BB6D3B0868EB618EE2064A49B1B06AA18385D6'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_crime_MHNG.json' = 'E21E481912DE6F5A5644F14C434197C4F9421DD9DDABF96EC92536423236FF78'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_crime_MSUZ.json' = '36DA597859AC5063A998B2747C744E14CBE277D52C4916D0783A3C39AB2C15C2'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_crime_MTRS.json' = '773625A76039968967FE726F3B46D6E47572BEAAE773129085CD4589A6E79234'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_crime_MVOL.json' = '190192B990174A32029164B0637335251B134D14F2AB210B263A4EC2D8A448E7'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_crime_SVIR.json' = 'FC078C6B159B43EE47E69109EEB2729362758D81097FB37D941055CDA8295B39'
  'Ostranauts_Data/StreamingAssets/data/pledges/pledges.json' = '2F6E18C2A897009696D95817BD29A5ACBAEAB8C54A9A9B3A4A5CFE0522BE7114'
  'Ostranauts_Data/StreamingAssets/data/pledges/pledges_crime_BCER.json' = '498064237A0C79EFAA9F149BE7BA9DE65ACF8147ECEB8F077395850296939BB4'
  'Ostranauts_Data/StreamingAssets/data/pledges/pledges_crime_EJDR.json' = '44FB04E52867E75728DA6EA75807855242E4DA7E8D88EA03FFE4A7CF2C759E02'
  'Ostranauts_Data/StreamingAssets/data/pledges/pledges_crime_HQCH.json' = '36C684C938DA27FB07A146E05EB2F6245DF554CBA016AE3E24FF953A7580AFFE'
  'Ostranauts_Data/StreamingAssets/data/pledges/pledges_crime_JATL.json' = '1CC02CFF42FAD1442974696D7C541F8F57C1078E90D8BA3BB964F73629E18DBD'
  'Ostranauts_Data/StreamingAssets/data/pledges/pledges_crime_JFTS.json' = '62093785BC72D2B274F8314726C4E4C66346AD1F8DC7DDDFC0B84BAD2300992D'
  'Ostranauts_Data/StreamingAssets/data/pledges/pledges_crime_MHNG.json' = 'F9B4A3EA65D9042D7FD29DE63F19C73A4CB95861AE61C57D97768ED86CA783A7'
  'Ostranauts_Data/StreamingAssets/data/pledges/pledges_crime_MSUZ.json' = '80093553F71D61D7992E6EF0AA407D72AE8A3444DADDA3B7A1A91E8453A9284E'
  'Ostranauts_Data/StreamingAssets/data/pledges/pledges_crime_MTRS.json' = 'C2D559E2FF82902731EBF1B32C3285DE560D238569D049BB8FBC177531F13979'
  'Ostranauts_Data/StreamingAssets/data/pledges/pledges_crime_MVOL.json' = '90EB717DF302654A6CDA0451B7FC22517B8C5D73E56A89CE5EA97784AD770B13'
  'Ostranauts_Data/StreamingAssets/data/pledges/pledges_crime_SVIR.json' = '699336266106E2262763B7F2C1D5ACC38C340C9CF1FB8319F22BF270D361B8F9'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_encounters.json' = '1BE394C26F014838F095D24B914807F3C733A94EBD4ACB56BA8BA458D6BD7D24'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions2.json' = '6CE524733DA6728B6E2FBF550A0E7ACE6D87882CAA69B7CC52DF81D4E29E4324'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_events.json' = '9BFF239F9FDB9994E88B8B89D7891FDB25583007B810E2B4BD2AB0FDA06A1C45'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_events_ffwd.json' = '3CE19D0082A9A140EC264842892209F765DF8283B2AC11D8499C03C25627FE7A'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_relationships.json' = '8025AEE512B0C4721D9B2AE88508A23F4343E25E17165E6318316C131F064F11'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_social_core.json' = '9CDAD996262584B5DC05B6DB3126678AF38F3910CA553B400F8FFFBC30C35400'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_social_relationships.json' = '7CAF9DEDAAC35AF6CCE6029AC75D30F7F27CDBB2315196FDF671054D527FCB8A'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_fixer.json' = '4632DFE9307F32FC4F2CA7A609C870B650BAD82F9450E1713B4FF607AEF509B9'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_honeypot.json' = 'C98A2CB40007FA9E1B5B04D1C2065BF4723DBEBD66B4877C6781C8C6868C1ECA'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_port_authority.json' = '1555DE2F113D015D5784F0542FC5107A6860E4A330471EE89E995F43BB599845'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_stk_follow.json' = '79293E0835E49061B9C16C78D901BF66CF956AD796EFFCD5C8637044DAF51D15'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_modeswitch.json' = '8EEA39250D3B5A56022D71D6C4A0FA893FDA7B3346CB6F9DF036E58EF2A28DD9'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_slots.json' = 'B7B701F5DF6B7B566F18E933A7197B3CA873BEB8DE1AAF31DA9CCEF4D08FB40B'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_slots_wield.json' = '9F598C3CE2D05A2AAA11D99F7BDB706F6F0DC1504A1CAB91E49C88009D3094F6'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_legacy.json' = 'C60137C1055A6DBFE8CE0295977B1180721AF31BD8E9647288657E76503C39B8'
  'Ostranauts_Data/StreamingAssets/data/plots/plots.json' = '41F7F9C8A1FFD3EFF628C7C1A98CD5AA072FAAD1EF3CA11C3014265085849678'
  'Ostranauts_Data/StreamingAssets/data/interaction_overrides/interaction_overrides.json' = '8AF68982D2CD7DFFC69A8A5191B230E0791A0EFB2E747BA53F9561DDE9F67E25'
  'Ostranauts_Data/StreamingAssets/data/plot_beat_overrides/plot_beat_overrides.json' = 'F6AEB98424BAF4638047E62CCC9C0E7D482FD4342BEE1F214FB37ACD46BC30B1'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_jobs.json' = '138629337E1A592071C887136B2FE6872B0C5E38B2911718E3466584ADB05592'
  'Ostranauts_Data/StreamingAssets/data/condowners/condowners_combat.json' = '3CDEA9A321AD356163B7EAC7C92699BE3289194950A46D0BCF3647EFF79AB3A6'
  'Ostranauts_Data/StreamingAssets/data/condowners/condowners_legacy.json' = 'F413F4084026AD88F3788584B66E6A0ECA74DAE31C8718E4FF4701718AF938B4'
  'Ostranauts_Data/StreamingAssets/data/condowners/condowners_meat.json' = 'F3769CB4064EC61B6467EA0911984ADA8BBC3D23C4757FD9E5AA36D15E9C77B6'
  'Ostranauts_Data/StreamingAssets/data/condowners/condowners_mining.json' = '7BE426A33BFF61FDABFDD5115AED25E1A5848DED02310CA990F1021CADFDAD79'
  'Ostranauts_Data/StreamingAssets/data/condowners/condowners_navmods.json' = '1C6C1037912E9FC153C7A5453B1F8D2DD6E34D3AC72383A18CAD9749D8C75358'
  'Ostranauts_Data/StreamingAssets/data/condowners/condowners_plots.json' = 'E800D77AB1DE602406AF5C69D1172C671AEC8DE74BBBF772BCFD9EFAA34A4F4E'
  'Ostranauts_Data/StreamingAssets/data/condowners/condowners_reactor.json' = '603B8A4A58EE71EACDB0EC5918085CE02268F968E56F32B441BD76A3205508BA'
  'Ostranauts_Data/StreamingAssets/data/condowners/condowners_ship_combat.json' = '48FC3F1E9A1DD37662350A1691E443964874F6F39CF1E69EF857D2C36FB4DB38'
  'Ostranauts_Data/StreamingAssets/data/condowners/condowners_smoking.json' = 'ABFE8FF2F597C70E4F00B2086BEB88E27DD5AD32B796EE302B20761C633C82D8'
  'Ostranauts_Data/StreamingAssets/data/condowners/condowners_wounds.json' = '70E6F74E6CE82D704EF60020A3D89239778B2BB36B593D1394DA993813CEB9A6'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_combat.json' = 'CD72A8B67F40E970F5E3C80E2CDDA35CB064AF1234161AADD0A61E86C02CF88C'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_mining.json' = '9B6B0DC7F6C2AE65FDF4D1ADC3A2FE47BBEA56ED5CB74E0D132C3CA5ACB8A8E4'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_modeswitch_mining.json' = '1C709691BA1CA4B46AAF5C0232862A3F7434E6CF3D82D31D22942D8F97B65BE8'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_ship_to_ship.json' = 'F2E29E95E6196203725633A520B47C9681B4A5C3547C47A85B6D7BB25830E2B5'
  'Ostranauts_Data/StreamingAssets/data/careers/careers.json' = '27FBABE1163BC819DF5963C4F808DB1C2C33A107D48292E08B891A9165358C33'
  'Ostranauts_Data/StreamingAssets/data/conditions/conditions.json' = 'DF67BE5E8EF81AA4CF329942F42CAC9268D064BB98A4C73D0E81AAAF4216803D'
  'Ostranauts_Data/StreamingAssets/data/condowners/condowners.json' = '59A4993AE11E4DD29551E9F6201BCC05900B2F65253E2387589962A8085F6968'
  'Ostranauts_Data/StreamingAssets/data/condowners/condowners_suits.json' = 'DFDB4F51D8AA0183835111BBDA046B155DE2A3C4DF82A0B8789BF4BE08118353'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions.json' = '04E1F3FB0D9004133E7210816F31B26B1B5F0729E4057AD14095CAA6F126FF23'
  'Ostranauts_Data/StreamingAssets/data/interactions/interactions_qol.json' = '3BB23307E25C0ADAD0F6485A0EDAF1F37334ED349DF5413B25F3164708422DF3'
  'Ostranauts_Data/StreamingAssets/data/pda_apps/pda_apps.json' = '0A82FC865A57EC24EA3425064517A08E81B37BCFA0888F12F85728746BEBA141'
  'Ostranauts_Data/Managed/Assembly-CSharp.dll' = '1180A26994FC58E49C6B25B888F9953BF521964A58BD48A52885C6FA2012ADAF'
  'Ostranauts_Data/globalgamemanagers' = '71EBE033CD99F1FB7E4A02299DB8BDF924E6A6E5E9F9A9CECFD997EE46E9B1DA'
  'Ostranauts_Data/StreamingAssets/data/info/infoNodes.json' = 'CE2B7685591914918F337D2CE4A89E5DAAE23365098EE2F41EB0384A72832100'
  'Ostranauts_Data/StreamingAssets/data/tips/tips.json' = '38A2D52C0BF6EAC4058E5D03D5001155DA86F9154038D780FC645D5C5A1B2C7C'
  'Ostranauts_Data/StreamingAssets/data/strings/strings.json' = '55FA4B698A530EAD1F3DFFB1B01343CC133C5765340E20DE1C4663FE9DB45316'
}
foreach ($manifestName in 'manual-images','scene-images','encounter-images') {
    $manuals=Get-Content -Raw -Encoding UTF8 -LiteralPath "$PSScriptRoot\$manifestName.json" | ConvertFrom-Json
    foreach ($image in $manuals.PSObject.Properties) {
        $gameHashes.Add("Ostranauts_Data/StreamingAssets/images/"+$image.Name,$image.Value.sha256)
    }
}
foreach ($file in $gameHashes.Keys) {
    if ((Get-FileHash -LiteralPath (Join-Path $game $file)).Hash -ne $gameHashes[$file]) {
        throw "Review game update before building: $file"
    }
}
function Get-PinnedFile($name, $url, $hash) {
    $path = Join-Path $build $name
    if (!(Test-Path -LiteralPath $path)) {
        Invoke-WebRequest -Uri $url -OutFile $path -UseBasicParsing
    }
    if ((Get-FileHash -LiteralPath $path).Hash -ne $hash) { throw "Checksum mismatch: $name" }
    return $path
}
[void][IO.Directory]::CreateDirectory($package)
$archive = Get-PinnedFile 'BepInEx.zip' 'https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip' '6C57A714A892EFB4E9E1FEF63D608A3391F30EC984031C465404E4EE381A0755'
$license = Get-PinnedFile 'BepInEx-LICENSE.txt' 'https://raw.githubusercontent.com/BepInEx/BepInEx/v5.4.23.6/LICENSE' 'E6E534EF6F4347B6449407EE046A3D09CB0174C6F688C996AD0BED94B74B3933'
Expand-Archive -LiteralPath $archive -DestinationPath $loader
Copy-Item -LiteralPath $license -Destination $package
foreach ($dir in 'BepInEx\core','BepInEx\plugins\OstraCNPreview') {
    [void][IO.Directory]::CreateDirectory((Join-Path $payload $dir))
}
foreach ($file in 'winhttp.dll','doorstop_config.ini','.doorstop_version') {
    Copy-Item -LiteralPath (Join-Path $loader $file) -Destination $payload
}
Copy-Item "$loader\BepInEx\core\*.dll" -Destination "$payload\BepInEx\core"
& node "$base\tools\generate.cjs" $game
if ($LASTEXITCODE -ne 0) { throw 'Data validation failed' }
& node "$base\tools\test.cjs" $game
if ($LASTEXITCODE -ne 0) { throw 'Test failure' }
$generated = Join-Path $build 'generated'
$modFiles = @('mod_info.json') + @($gameHashes.Keys | Where-Object { $_.StartsWith('Ostranauts_Data/StreamingAssets/data/') } |
    ForEach-Object { $_.Substring('Ostranauts_Data/StreamingAssets/'.Length).Replace('/','\') })
foreach ($file in $modFiles) {
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName("$payload\Ostranauts_Data\Mods\OstraCNPreview\$file"))
    Copy-Item -LiteralPath "$generated\OstraCNPreview\$file" -Destination "$payload\Ostranauts_Data\Mods\OstraCNPreview\$file"
}
$m = Join-Path $game 'Ostranauts_Data\Managed'
$refs = @('mscorlib','System','System.Core','netstandard','UnityEngine','UnityEngine.CoreModule',
    'UnityEngine.UI','UnityEngine.UIModule','Unity.TextMeshPro','UnityEngine.TextRenderingModule',
    'UnityEngine.TextCoreFontEngineModule','UnityEngine.TextCoreTextEngineModule',
    'Unity.InputSystem','UnityEngine.IMGUIModule','Newtonsoft.Json') | ForEach-Object {"/r:$m\$_.dll"}
$refs += @("/r:$payload\BepInEx\core\BepInEx.dll","/r:$payload\BepInEx\core\0Harmony.dll","/r:$m\Assembly-CSharp.dll")
$dll = "$payload\BepInEx\plugins\OstraCNPreview\OstraCNPreview.dll"
$sources=Get-ChildItem -LiteralPath "$base\runtime" -Filter '*.cs' -File | Sort-Object Name | ForEach-Object FullName
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /utf8output /target:library /nostdlib /noconfig /optimize+ /codepage:65001 "/out:$dll" $refs $sources "$generated\Table.g.cs"
if ($LASTEXITCODE -ne 0) { throw 'Plugin build failed' }
$hashes = [ordered]@{}
foreach ($file in Get-ChildItem -LiteralPath $payload -File -Recurse -Force | Sort-Object FullName) {
    $rel = $file.FullName.Substring($payload.Length + 1).Replace('\','/')
    $hashes[$rel] = (Get-FileHash -LiteralPath $file.FullName).Hash
}
$json = [ordered]@{ game=$gameHashes; payload=$hashes } | ConvertTo-Json -Depth 4
[IO.File]::WriteAllText("$package\checksums.json",$json)
foreach ($name in 'setup.ps1','install.cmd','uninstall.cmd','README.txt','previous-0.18.json','previous-0.19.json','previous-0.20.json','previous-0.21.json','previous-0.22.json','previous-0.23.json','previous-0.24.json','previous-0.25.json','previous-0.26.json','previous-0.27.json','previous-0.28.json','previous-0.29.json','previous-0.30.json','previous-0.31.json','previous-0.32.json','previous-0.33.json','previous-0.34.json','previous-0.35.json','previous-0.36.json') {
    Copy-Item -LiteralPath "$base\installer\$name" -Destination $package
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
Copy-Item -LiteralPath "$base\installer\THIRD-PARTY" -Destination $package -Recurse
$zip = Join-Path $stage "OstraCN-$version.zip"
[IO.Compression.ZipFile]::CreateFromDirectory($package,$zip,[IO.Compression.CompressionLevel]::Optimal,$true)
Copy-Item -LiteralPath $zip -Destination "$build\OstraCN-$version.zip" -Force
Write-Host "Built $build\OstraCN-$version.zip"
# Only remove the temporary files created by this build, not previous user builds.
$items = @(Get-ChildItem -LiteralPath $stage -Recurse -Force)
if ((Resolve-Path -LiteralPath $stage).Path -ne $stage -or
    (Get-Item -LiteralPath $stage).Attributes -band [IO.FileAttributes]::ReparsePoint -or
    ($items | Where-Object { !$_.FullName.StartsWith("$stage\") -or ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) })) {
    throw "Unexpected staging path $stage"
}
foreach ($item in $items | Sort-Object FullName -Descending) {
    if ($item.PSIsContainer -and [IO.Directory]::GetFileSystemEntries($item.FullName).Length) {throw 'Nonempty build folder'}
    Remove-Item -LiteralPath $item.FullName
}
if (![IO.Directory]::GetFileSystemEntries($stage).Length) { Remove-Item -LiteralPath $stage }
