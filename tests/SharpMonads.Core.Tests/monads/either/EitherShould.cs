using SharpMonads.Core.monads.either;

namespace SharpMonads.Core.Tests.monads.either;

public class EitherShould
{
    private static Either<string, int> Increment(int x) => Either<string, int>.FromRight(x + 1);
    private static Either<string, int> Double(int x) => Either<string, int>.FromRight(x * 2);

    [Test]
    [Arguments(0)]
    [Arguments(5)]
    [Arguments(-3)]
    public async Task SatisfyTheLeftIdentityLaw(int value)
    {
        var either = Either<string, int>.FromRight(value).Bind(Increment);
        
        await Assert.That(either).IsEqualTo(Increment(value));
    }

    [Test]
    public async Task SatisfyTheRightIdentityLawForRight()
    {
        var either = Either<string, int>.FromRight(42);
        
        await Assert.That(either.Bind(Either<string, int>.FromRight)).IsEqualTo(either);
    }

    [Test]
    public async Task SatisfyTheRightIdentityLawForLeft()
    {
        var either = Either<string, int>.FromLeft("boom");
        
        await Assert.That(either.Bind(Either<string, int>.FromRight)).IsEqualTo(either);
    }

    [Test]
    [Arguments(10)]
    [Arguments(-1)]
    public async Task SatisfyTheAssociativityLaw(int value)
    {
        var either = Either<string, int>.FromRight(value);
        var chained = either.Bind(Increment).Bind(Double);
        var nested = either.Bind(x => Increment(x).Bind(Double));
        
        await Assert.That(chained).IsEqualTo(nested);
    }

    [Test]
    public async Task MapConsistentlyWithBind()
    {
        var either = Either<string, int>.FromRight(7);
        var expected = either.Bind(x => Either<string, int>.FromRight(x + 100));
        var result = either.Map(x => x + 100);

        await Assert.That(result).IsEqualTo(expected);
    }
    
    [Test]
    public async Task MatchTheRightBranchWhenItIsRight()
    {
        var label = Either<string, int>.FromRight(5).Match(e => $"left {e}", x => $"right {x}");
        
        await Assert.That(label).IsEqualTo("right 5");
    }

    [Test]
    public async Task MatchTheLeftBranchWhenItIsLeft()
    {
        var label = Either<string, int>.FromLeft("boom").Match(e => $"left {e}", x => $"right {x}");
        
        await Assert.That(label).IsEqualTo("left boom");
    }

    [Test]
    public async Task NotInvokeTheBinderAndPreserveTheLeftWhenItIsLeft()
    {
        var invoked = false;
        var either = Either<string, int>.FromLeft("boom").Bind(x =>
        {
            invoked = true;
            return Either<string, int>.FromRight(x);
        });

        await Assert.That(invoked).IsFalse();
        await Assert.That(either).IsEqualTo(Either<string, int>.FromLeft("boom"));
    }

    [Test]
    public async Task NotInvokeTheMapperAndPreserveTheLeftWhenItIsLeft()
    {
        var invoked = false;
        var either = Either<string, int>.FromLeft("boom").Map(x =>
        {
            invoked = true;
            return x + 1;
        });

        await Assert.That(invoked).IsFalse();
        await Assert.That(either).IsEqualTo(Either<string, int>.FromLeft("boom"));
    }

    [Test]
    public async Task TransformTheLeftValueWithMapLeft()
    {
        var either = Either<string, int>.FromLeft("boom").MapLeft(e => e.Length);
        
        await Assert.That(either).IsEqualTo(Either<int, int>.FromLeft(4));
    }

    [Test]
    public async Task NotInvokeMapLeftAndPreserveTheRightWhenItIsRight()
    {
        var invoked = false;
        var either = Either<string, int>.FromRight(7).MapLeft(e =>
        {
            invoked = true;
            return e.Length;
        });

        await Assert.That(invoked).IsFalse();
        await Assert.That(either).IsEqualTo(Either<int, int>.FromRight(7));
    }

    [Test]
    public async Task ThrowWhenAccessingTheRightOfALeft()
    {
        var left = Either<string, int>.FromLeft("boom");
        
        await Assert.That(() => left.Right).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ThrowWhenAccessingTheLeftOfARight()
    {
        var right = Either<string, int>.FromRight(1);
        
        await Assert.That(() => right.Left).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProduceTheSameResultWithLinqQuerySyntax()
    {
        var either = Either<string, int>.FromRight(3);
        var query =
            from x in either
            from y in Increment(x)
            select x + y;

        var result = either.Bind(x => Increment(x).Map(y => x + y));

        await Assert.That(query).IsEqualTo(result);
        await Assert.That(query).IsEqualTo(Either<string, int>.FromRight(7));
    }

    [Test]
    public async Task ShortCircuitTheLinqQueryOnLeft()
    {
        var expected = Either<string, int>.FromLeft("boom");
        
        var query =
            from x in Either<string, int>.FromLeft("boom")
            from y in Increment(x)
            select x + y;

        await Assert.That(query).IsEqualTo(expected);
    }

    [Test]
    public async Task ReturnTheFallbackValueWhenItIsLeft()
    {
        await Assert.That(Either<string, int>.FromLeft("boom").RightOr(99)).IsEqualTo(99);
        await Assert.That(Either<string, int>.FromRight(1).RightOr(99)).IsEqualTo(1);
    }

    [Test]
    public async Task FlipTheBranchesWhenSwapping()
    {
        await Assert.That(Either<string, int>.FromRight(7).Swap()).IsEqualTo(Either<int, string>.FromLeft(7));
        await Assert.That(Either<string, int>.FromLeft("boom").Swap()).IsEqualTo(Either<int, string>.FromRight("boom"));
    }

    [Test]
    public async Task ChainAsynchronouslyWithBindAsyncOnRight()
    {
        var either = await Either<string, int>.FromRight(3)
            .BindAsync(x => Task.FromResult(Either<string, int>.FromRight(x + 1)));

        await Assert.That(either).IsEqualTo(Either<string, int>.FromRight(4));
    }

    [Test]
    public async Task ShortCircuitBindAsyncOnLeft()
    {
        var invoked = false;
        var either = await Either<string, int>.FromLeft("boom")
            .BindAsync(x =>
            {
                invoked = true;
                return Task.FromResult(Either<string, int>.FromRight(x));
            });

        await Assert.That(invoked).IsFalse();
        await Assert.That(either).IsEqualTo(Either<string, int>.FromLeft("boom"));
    }

    [Test]
    public async Task MapAsynchronouslyOnRight()
    {
        var either = await Either<string, int>.FromRight(3)
            .MapAsync(x => Task.FromResult(x * 2));

        await Assert.That(either).IsEqualTo(Either<string, int>.FromRight(6));
    }

    [Test]
    public async Task ShortCircuitMapAsyncOnLeft()
    {
        var invoked = false;
        var either = await Either<string, int>.FromLeft("boom")
            .MapAsync(x =>
            {
                invoked = true;
                return Task.FromResult(x * 2);
            });

        await Assert.That(invoked).IsFalse();
        await Assert.That(either).IsEqualTo(Either<string, int>.FromLeft("boom"));
    }

    [Test]
    public async Task InvokeTheMethodTheLeftBranchWhenItIsLeft()
    {
        var either = Either<string, int>.FromLeft("error");
        var invoked = false;
        
        either.IfLeft(() =>{invoked = true;});
        
        await Assert.That(invoked).IsTrue();
    }
    
    [Test]
    public async Task NotInvokeTheMethodTheLeftBranchWhenItIsRight()
    {
        var either = Either<string, int>.FromRight(42);
        var invoked = false;
        
        either.IfLeft(() => {invoked = true;});
        
        await Assert.That(invoked).IsFalse();
    }
    
    [Test]
    public async Task ThrowArgumentNullExceptionWhenLeftIsNull()
    {
        var either = Either<string, int>.FromRight(42);
        
        Assert.Throws<ArgumentNullException>(() => either.IfLeft(null));
    }
    
    [Test]
    public async Task InvokeTheMethodTheRightBranchWhenItIsRight()
    {
        var either = Either<string, int>.FromRight(24);
        var invoked = false;
        
        either.IfRight(() =>{invoked = true;});
        
        await Assert.That(invoked).IsTrue();
    }

    [Test]
    public async Task ThrowArgumentNullExceptionWhenRightIsNull()
    {
        var either = Either<string, int>.FromRight(42);
        
        Assert.Throws<ArgumentNullException>(() => either.IfRight(null));
    }
    
    [Test]
    public async Task NotInvokeTheMethodTheRightBranchWhenItIsLeft()
    {
        var either = Either<string, int>.FromLeft("error");
        var invoked = false;
        
        either.IfRight(() => {invoked = true;});
        
        await Assert.That(invoked).IsFalse();
    }
}
