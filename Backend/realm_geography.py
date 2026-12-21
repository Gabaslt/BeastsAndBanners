"""Persistent deterministic realm geography. No coordinates or travel times are client-authoritative."""
import math
CITY_SPACING=4
WORLD_RADIUS=18
WORLD_MAX_CITIES=48
FORT_SPACING=12
FORT_OFFSET=2
FORT_PROTECTION=300
RAID_RADIUS=18

def spawn(player_id):
    """Integer square spiral, collision-free for distinct positive database IDs."""
    n=max(0,player_id-1)
    if n==0:return 0,0
    ring=(math.isqrt(n)+1)//2
    while (2*ring+1)**2-1<n:ring+=1
    side=2*ring;offset=(2*ring+1)**2-1-n
    if offset<side:x,z=ring-offset,-ring
    elif offset<2*side:x,z=-ring,-ring+(offset-side)
    elif offset<3*side:x,z=-ring+(offset-2*side),ring
    else:x,z=ring,ring-(offset-3*side)
    return x*CITY_SPACING,z*CITY_SPACING

def distance_sq(x,z,a,b):return (a-x)**2+(b-z)**2

def in_range(x,z,a,b,radius=RAID_RADIUS):
    return distance_sq(x,z,a,b)<=radius*radius

def travel_seconds(x,z,a,b):
    # Round up after exact distance to avoid request order or client-specific timing.
    return 30+math.ceil(math.sqrt(distance_sq(x,z,a,b))*3)

def fort_positions(x,z):
    low_x=(x-WORLD_RADIUS-FORT_OFFSET)//FORT_SPACING
    high_x=(x+WORLD_RADIUS-FORT_OFFSET)//FORT_SPACING
    low_z=(z-WORLD_RADIUS-FORT_OFFSET)//FORT_SPACING
    high_z=(z+WORLD_RADIUS-FORT_OFFSET)//FORT_SPACING
    out=[]
    for ix in range(low_x,high_x+1):
        for iz in range(low_z,high_z+1):
            fx=ix*FORT_SPACING+FORT_OFFSET;fz=iz*FORT_SPACING+FORT_OFFSET
            if in_range(x,z,fx,fz,WORLD_RADIUS):
                level=1+(abs(ix*7919+iz*104729)%3)
                out.append((f"fort_{fx}_{fz}",fx,fz,level))
    return out

def garrison(level,occupied):
    base=[12+4*level,4+3*level,6+3*level,2 if level>=3 else 0]
    return [(n*7+4)//5 for n in base] if occupied else base

def route(x,z,a,b):
    return dict(fromX=x,fromZ=z,toX=a,toZ=b)
