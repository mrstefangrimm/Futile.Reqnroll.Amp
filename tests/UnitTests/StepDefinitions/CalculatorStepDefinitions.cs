using Reqnroll.Amp;
using Xunit;

namespace UnitTests.StepDefinitions
{
    [Binding]
    public sealed partial class CalculatorStepDefinitions
    {
        private Dictionary<string, WebApiProfile>? _webApiProfiles;
        private WebApiProfile? _webApiProfile;
        private Exception? _exception;

        [Given("WebApi profile is defined in reqnroll.ampsettings.json")]
        public void GivenWebApiProfileIsDefinedInReqnroll_Ampsettings_Json()
        {
            _webApiProfiles = new Dictionary<string, WebApiProfile>
            {
                { "first", new WebApiProfile { Url = "https://localhost:5001" } },
            };
        }

        [Given("no WebApi profile is defined in reqnroll.ampsettings.json")]
        public void GivenNoWebApiProfileIsDefinedInReqnroll_Ampsettings_Json()
        {
            _webApiProfiles = [];
        }

        [When("no name is provided")]
        public void WhenNoNameIsProvided()
        {
            TryGetProfile(null);
        }

        [When("the name {string} is provided")]
        public void WhenTheNameIsProvided(string profileName)
        {
            TryGetProfile(profileName);
        }

        [Then("the profile should be selected")]
        public void ThenTheProfileShouldBeSelected()
        {
            Assert.Null(_exception);
            Assert.Equal("https://localhost:5001", _webApiProfile?.Url);
        }

        [Then("an InvalidOperationException should be thrown")]
        public void ThenAnInvalidOperationExceptionShouldBeThrown()
        {
            Assert.IsType<InvalidOperationException>(_exception);
        }

        private void TryGetProfile(string? profileName)
        {
            try
            {
                _webApiProfile = HttpClientDriverFake.GetProfile(_webApiProfiles, profileName);
            }
            catch (Exception ex)
            {
                _exception = ex;
            }
        }

    }
}
