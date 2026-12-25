"""Original inks, 4 x 4 cells. Coordinates within each cel are in [0,200]."""
from pathlib import Path
import resvg_py
root=Path.cwd()
def paint(gold):
    ink,low,mid,steel,lit,ivory,metal,fire,deep,hair,skin,skin2 = ((
      '281634','452238','894332','c57637','ffcb68','fffbe4','f3aa49','ffea92','a75532','ffe3a1','ffcf85','df8046') if gold else (
      '080f24','141f37','283b56','506882','7edbde','f3fff4','d6a260','42f5de','05647b','b4d4e5','ffd4b1','bd7865'))
    body=[]
    def cel(n):
        if body:body.append('</g>')
        body.append(f'<g transform="translate({200*(n%4)} {200*(n//4)})">')
    def path(fill,d,stroke=None,w=1):
        line=f' stroke="#{stroke}" stroke-width="{w}" stroke-linejoin="round"' if stroke else ''
        body.append(f'<path fill="#{fill}" d="{d}"{line}/>')
    def line(c,w,d):
        body.append(f'<path fill="none" stroke="#{c}" stroke-width="{w}" d="{d}"/>')
    # profile, neck, mask and swept-back bangs
    cel(0)
    path(low,'M75 102L128 119 119 171 69 150Z')
    path(skin2,'M64 72Q104 39 145 74L145 92 151 103 146 107 141 127 112 129 103 145 76 119Z',ink,3)
    path(skin,'M116 76L143 84 141 92 150 103 142 105 137 121 114 118 104 105Z')
    path(ink,'M104 95L143 103 142 126 122 137 77 119 65 101Z')
    path(mid,'M117 104L142 107 134 112 136 121 113 115 96 103Z')
    path(steel,'M88 99L119 106 133 118 114 111Z')
    line(metal,1.6,'M97 99L119 107 142 106M119 107L139 124')
    path(ink,'M116 82L145 84 140 94 129 93Z')
    path(fire,'M125 86L143 87 137 91 131 91Z')
    path(ivory,'M134 87L142 87 135 90Z')
    path(steel,'M36 62Q51 27 85 31L74 19Q115 26 132 45L141 32 145 53Q164 70 173 107L149 87 156 116 134 76 110 108 112 87 79 129 75 114Q59 114 37 136L54 105 25 111 43 84 16 85Z',ink,2.4)
    path(hair,'M21 86L54 63 29 61Q44 39 93 37L75 19Q116 29 129 45L141 34Q140 46 157 65L172 105 140 69 155 103 131 67Q132 83 99 112L115 71 75 111 82 90 39 120 61 92 32 99 69 68Z')
    path(ivory,'M37 61Q66 31 112 42L87 26Q125 37 148 62L164 84 129 56 139 69Q120 60 108 89L110 65 83 89 98 61 61 71 77 57Z')
    path(steel,'M127 67Q119 84 111 90L119 71ZM60 102L101 65 79 95 88 79Z')
    line(ivory,1.8,'M23 74 Q65 20 121 40M88 32Q136 35 172 90M39 102Q69 96 90 77')
    path(ink,'M17 67L74 60 86 72 67 84 32 81Z')
    path(metal,'M35 87L53 56 60 60 51 84ZM45 84L77 41 59 79Z')
    path(fire,'M64 59L72 68 59 77 55 67Z')
    line(metal,1.4,'M87 96L80 130 86 139')
    path(ivory,'M81 117L84 130 78 137 77 128Z')
    # layered doublet, rib plates, belt, collar
    cel(1)
    path(ink,'M42 31Q108 12 140 42L154 70 130 118 149 164 81 184 44 151 62 118 34 57Z',steel,2)
    path(mid,'M41 52Q74 35 142 49L148 75 106 115 78 108Z')
    path(low,'M47 56L127 62 92 94 72 93Z')
    path(steel,'M84 48L148 52 152 68 122 81 140 66Z')
    path(lit,'M127 40Q155 50 154 72L136 99 145 66Z')
    for i in range(3):
        y=85+i*13
        path(low,f'M68 {y}L112 {y+7} 139 {y-7} 132 {y+7} 93 {y+22} 64 {y+8}Z')
        line(steel,2,f'M65 {y+2}L101 {y+15} 135 {y}')
        line(metal,1.1,f'M109 {y+16}L134 {y+4}')
    path(deep,'M56 120Q104 139 136 113L143 133 73 150 46 139Z')
    path(fire,'M54 121Q104 134 138 112Q95 140 54 121')
    path(mid,'M51 146L143 125 148 138 72 165Z',metal,2)
    path(metal,'M103 143L120 127 134 139 115 156Z')
    path(ink,'M110 142L120 133 128 139 115 150Z')
    path(lit,'M115 141L121 137 122 143 115 146Z')
    path(deep,'M28 9Q66 16 139 15L142 43 104 65 53 55Z',ink,3)
    path(lit,'M34 15Q92 37 143 23L111 38 140 34 85 58 119 39 67 47Z')
    path(ink,'M50 51L142 41 101 65Z')
    line(metal,2,'M34 16Q88 51 142 20M63 52L108 61 142 42')
    # sleeve / gauntlet / trouser / boot shaft, all point down
    for n in range(2,6):
        cel(n)
        broad=n in (2,4)
        if broad:
            path(ink,'M60 18Q115 3 137 20L152 85 143 128 123 181 76 178 57 143 48 99 55 78Z',mid,3)
            path(mid,'M60 25L128 22 144 88 130 142 135 100 116 122 125 75 70 107 99 78 60 86Z')
            path(low,'M62 33L102 29 121 71 55 103 84 102 69 129 119 103 89 139 66 146 52 94Z')
            path(steel,'M126 22L145 92 124 118 135 92 119 81 129 76Z')
            line(metal,2,'M135 42L148 85 134 124M63 139L129 124 72 159')
            path(lit,'M135 45L152 88 141 103 145 85Z')
        else:
            path(ink,'M58 22L103 7 147 22 116 179 82 179Z',mid,2)
            path(mid,'M91 35L144 16 123 103 104 153 112 101Z')
            path(steel,'M117 59L144 19 118 140 123 73Z')
            path(lit,'M148 15L126 113 136 48Z')
            for j in range(4):
                y=60+22*j
                line(metal if j in (0,3) else steel,2,f'M{70+j*3} {y}L104 {y+11} {132-j*4} {y-9}')
            path(mid,'M50 20L101 6 154 16 128 56 99 69 59 48Z',metal,2)
            path(steel,'M98 11L149 18 102 57 119 30Z')
            path(metal,'M77 22L98 31 136 19 104 48Z')
            path(fire,'M95 23L112 27 101 41Z')
            path(low,'M71 154L120 153 125 179 78 183Z',metal,2)
    cel(6)
    path(ink,'M44 50L97 48 112 87 150 112 176 119 183 138 47 143 33 130Z',steel,3)
    path(mid,'M46 66L94 66 115 90 143 114 92 115 44 105Z')
    path(steel,'M98 77L145 111 169 117 124 119 107 103Z')
    line(metal,4,'M42 89L99 99 119 84M45 134L179 130')
    # blade drawn along positive X, grip at 39,100
    cel(7)
    path(ink,'M7 98L55 96 60 93 166 94 197 99 176 104 61 107 48 103 10 103Z',steel,1)
    path(metal,'M9 97L55 97 54 103 9 103Z')
    for j in range(8):
        x=13+4.7*j
        line(ink,2.8,f'M{x} 97L{x+3} 103')
    path(deep,'M53 94L169 95 198 99 171 104 56 106Z')
    path(lit,'M62 95L184 98 123 100 52 100Z')
    path(ivory,'M56 104L198 99 170 104 57 106ZM56 94L171 95 185 97Z')
    path(metal,'M46 86L57 92 90 98 59 97 55 103 85 102 58 107 39 115 50 104 51 96Z')
    path(ivory,'M40 86L59 95 52 97Z')
    path(fire,'M47 100L55 96 65 100 54 104Z')
    # The following three cels are skinned along travelling curves, root to tip.
    cel(8)
    path(steel,'M4 73Q42 22 99 80T197 75Q175 153 122 154L155 181Q85 155 75 124L71 158Q54 78 5 124Z')
    path(hair,'M4 80Q32 7 108 74Q160 125 196 51Q178 111 119 102L184 112Q121 156 77 89L87 136Q53 73 8 114Z')
    path(ivory,'M6 88Q52 19 119 90Q158 110 184 81Q151 127 104 92Q33 28 6 106Z')
    line(ivory,3,'M3 69Q41 4 118 77T196 41M7 93Q38 60 87 114T195 105')
    line(steel,3,'M20 76Q61 62 94 92T170 117')
    cel(9)
    path(deep,'M2 50Q45 113 90 64T198 40Q174 62 160 99L196 125Q131 98 91 141T3 132Z')
    path(lit,'M4 51Q45 112 90 62T196 41Q133 27 106 64T3 73Z')
    path(fire,'M78 124Q124 63 181 83Q134 76 103 121L177 113Q142 102 92 142T6 132Z')
    line(metal,3,'M2 69Q45 133 94 77T189 50M105 136L137 69 152 111')
    cel(10)
    path(ink,'M1 35L69 8Q139 23 197 6L160 52 191 60 167 111 198 166 101 184 38 158 1 153Z')
    path(low,'M4 40L52 19 177 19 144 48 161 75 41 96 132 101 176 154 52 166 4 136Z')
    path(mid,'M7 44L185 13 125 35 65 76 111 77 37 97 156 137 181 158 73 144 121 146 10 108Z')
    path(steel,'M48 20L189 11 132 21 98 34 118 26Z')
    line(metal,2,'M12 150Q93 184 188 159L154 111 170 81M91 179L130 125 152 145 134 167')
    path(deep,'M37 103L132 143 66 125 111 166Z')
    path(lit,'M116 149L128 137 136 141 127 144Z')
    cel(11)
    path(ink,'M33 57L125 44 160 86 149 130 79 155 36 123Z',metal,3)
    for i in range(4):
        x=50+i*24
        path(mid,f'M{x} 70L{x+20} 65 {x+23} 115 {x+15} 129 {x-2} 122Z',steel,2)
    path(steel,'M31 65L74 38 131 57 123 85 83 74 60 96Z',ink,4)
    cel(12)
    for i in range(3):
        y=85-i*25
        path(low,f'M15 {y+22}Q48 {y-23} 110 {y-20}L175 {y+9} 153 {y+53} 70 {y+74} 23 {y+45}Z',metal,3)
        path(steel,f'M54 {y+7}L103 {y-15} 165 {y+11} 135 {y+29} 149 {y+10} 112 {y+6}Z')
        line(lit,3,f'M41 {y+6}Q80 {y-21} 121 {y-9}L162 {y+10}')
    path(metal,'M61 67L102 36 136 54 87 104 104 64Z')
    path(fire,'M86 63L110 47 112 55 102 68Z')
    body.append('</g>')
    svg='<svg xmlns="http://www.w3.org/2000/svg" width="2048" height="2048" viewBox="0 0 800 800">'+''.join(body)+'</svg>'
    tag='Tomorrow' if gold else 'Today'
    (root/'Texture'/(tag+'.png')).write_bytes(resvg_py.svg_to_bytes(svg_string=svg))

if __name__=='__main__':
    paint(False)
    paint(True)
