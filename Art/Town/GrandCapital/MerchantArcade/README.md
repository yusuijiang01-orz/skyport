# 王城商业街｜精细街区样板（独立真实作者资源）

用户先后否定稀疏灰盒主城、并指出“主要就是没有细节”。本样板不再堆同款小屋，实际三种不同连排建筑：西侧石木商宅、中部三拱门开放市集大厅、东侧带十二边形塔身与阳台的工匠宅。白灰石、深蓝逐片瓦、金饰窗框和真实黄铜、木构件。三种屋顶核心、独立瓦片、建筑壳体等分模块可编辑。

- 全块真实尺度48×26m（包括人行铺石、喷泉及侧边设施），门面约42m长，最高侧塔约19.95m，实际三道拱廊入口可进入，真实通廊保持可行走，摊位柜台真实有货物。
- 原项目用户已认可的五类摊位、罗盘喷泉、模块库黄铜灯笼与公会徽记共15个真实链接实例，未改变原始源文件、没有嵌入用户参考图。三份原源文件SHA在清单。
- 独立 author 文件实际新网格与链接原网格、两套真实SKF1原生网格均通过5条通廊/街道路径的1311地面支撑与3888身体净空射线。真正的近景141405三角面、21批；远景81970三角面、20批（略去独立瓦片细层并仅降低非结构货品/喷泉的几何，保持建筑壳体和开放入口）。每批符合16位顶点和索引预算。实际移动端加载、帧率、光照、商铺NPC和经营交互尚无Unity实机验证。
- 已放入主城整体作者候选：中央城区西侧(-59,14)、实际基准标高8.02m、街面朝南。真实组合几何检查发现独立候选侧石缘影响新接入路径，因此实际在两侧石缘修2.6m通行口并移开花盆，重新导出近远景并验证。真实中心广场至商街路径、街内五条原路线通过组合三维网格测试，原地标与旧路线不受影响。仅作者场景接入，尚未接入Unity运行资源。
- 当前作者阶段可独立审查整体、近景和真实原生资源；没有把模型图称作引擎画面。需继续精化材料与环境道具、在真实城市语境中验收（整城仍未通过用户目标）。

重现：

    blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/build_merchant_arcade.py -- Art/Town/GrandCapital/MerchantArcade/Royal_Merchant_Arcade.blend /tmp/merchant-preview
    blender -b Art/Town/GrandCapital/MerchantArcade/Royal_Merchant_Arcade.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_merchant_arcade_lods.py -- /tmp/merchant-near near
    blender -b Art/Town/GrandCapital/MerchantArcade/Royal_Merchant_Arcade.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_merchant_arcade_lods.py -- /tmp/merchant-far far
    python3 tools/grand-capital/verify_merchant_arcade.py /tmp/merchant-near /tmp/merchant-far
    blender -b -t 4 --python-exit-code 1 --python tools/grand-capital/preview_merchant_arcade_native.py -- /tmp/merchant-near /tmp/merchant-native near

实际独立候选原生资源为各组SKF1位置/法线/顶点色；真实Unity材质还需要专门实现及测试，不能把Blender材质纹理当作已移植。
