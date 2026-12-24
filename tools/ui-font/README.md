# Native Unity Simplified Chinese UI font

`SkyportUnity/Assets/Resources/NotoSansCJKsc.otf` is an OFL subset of Noto Sans CJK SC Regular 2.004 (© 2014–2021 Adobe). The original copyright/license metadata is retained, with the subset family named Skyport UI SC. See `server/Noto-LICENSE.txt` for the full license. The shipped resource retains its filename and Unity asset GUID so existing loading is unchanged.

The original bundled font lacked 53 printable Unicode characters used in current C# or venue data, including 兽、矮、盾、锤、符、阶、终 and ！. The generator extends the existing coverage rather than pulling the full font into the mobile build. It takes a legally obtained upstream Noto Sans CJK Regular TTC (face index 2, SC), runs locally with Python fonttools, and preserves all previously mapped glyphs. Existing source/menu strings and default venue data are checked in CI; arbitrary external player text is not covered by this static check. No third-party font service or runtime downloads are introduced.

`python3 tools/ui-font/verify_font.py` uses the shipped font's Unicode cmap table (formats 4 and 12) directly, with no third-party Python dependency. The optional generator invocation is documented in `subset_font.py`.
