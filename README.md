* Broadcaster_Id
    * https://www.streamweasels.com/tools/convert-twitch-username-to-user-id/

* Client Id
    * https://dev.twitch.tv/console
	* Add an application and name it "RaffleCurrency"
	* Set the auth url to: https://twitchapps.com/tokengen/
	* Now you have the client id

* Generate oauth token
    * https://twitchapps.com/tokengen/
	* Set the client id from above
	* use the scope: channel:read:redemptions
		* scopes here: https://dev.twitch.tv/docs/authentication/scopes/

	