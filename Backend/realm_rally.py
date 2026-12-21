"""Alliance rally rules and deterministic integer division.
The participants' departure snapshots, not the client, are the sole combat inputs.
"""
RALLY_MUSTER=120
RALLY_MIN_MEMBERS=2
RALLY_MAX_MEMBERS=5
RALLY_LIMIT=3

def proportional(amount,weights):
    """Largest-remainder integer allocation, stable input order breaks ties.
    Sum is exactly amount; zero weights never receive awards.
    When amount <= total weight, each allocation is <= its weight.
    """
    total=sum(weights)
    if amount<0 or any(w<0 for w in weights):raise ValueError("negative allocation")
    if not total:
        if amount:raise ValueError("cannot allocate without weights")
        return [0]*len(weights)
    values,remainders=[],[]
    for w in weights:
        q,r=divmod(amount*w,total);values.append(q);remainders.append(r)
    order=sorted(range(len(weights)),key=lambda i:(-remainders[i],i))
    for i in order[:amount-sum(values)]:values[i]+=1
    return values

def aggregate(marches):
    return [sum(m["troops"][i] for m in marches) for i in range(4)]

def divide_losses(marches,losses):
    result=[[0]*4 for _ in marches]
    for c,n in enumerate(losses):
        split=proportional(n,[m["troops"][c] for m in marches])
        for i,value in enumerate(split):result[i][c]=value
    return result
